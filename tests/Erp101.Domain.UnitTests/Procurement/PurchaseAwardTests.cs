using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Domain.UnitTests.Procurement;

/// <summary>Rules T7–T25 of docs/modules/11-procurement-tracking.md.</summary>
public sealed class PurchaseAwardTests
{
    private static readonly DateOnly Today = new(2026, 11, 26);

    private static PurchaseRequest New(DateOnly? eta = null) => PurchaseRequest.Open(
        "PR-2026-001", null, null, null,
        new PurchaseData("Bearing", 10, UnitOfMeasure.Pcs, PurchasePriority.Normal, Guid.CreateVersion7(), eta, null));

    private static SupplierQuote Offer(PurchaseRequest r, decimal price, decimal? offered = null) => r.AddQuote(
        Guid.CreateVersion7(),
        new QuoteData(price, 7, 20, "", "", null, Today, ContactChannel.Email, "", offered)).Value;

    private static void Done(PurchaseRequest r, PurchaseStageKey key, bool skip = false)
    {
        var result = r.SetStage(key, true, null, key == PurchaseStageKey.MarketResearch && !skip ? Today : null, null, Today, skip);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code + ": " + result.Error.Description : "");
    }

    private static void SkipTo(PurchaseRequest r, PurchaseStageKey until)
    {
        foreach (var key in Enum.GetValues<PurchaseStageKey>().TakeWhile(k => k < until).Where(k => !r.Stage(k).Done))
        {
            Done(r, key, skip: true);
        }
    }

    /// <summary>A request split 6/4 between two suppliers priced 10 and 20.</summary>
    private static (PurchaseRequest, PurchaseAward, PurchaseAward) Split()
    {
        var r = New();
        var a = Offer(r, 10, 6);
        var b = Offer(r, 20, 4);
        Assert.True(r.SetAwards([new(a.Id, 6), new(b.Id, 4)]).IsSuccess);
        return (r, r.Awards.Single(x => x.QuoteId == a.Id), r.Awards.Single(x => x.QuoteId == b.Id));
    }

    [Fact]
    public void Every_stage_can_be_skipped_in_order_and_reopening_clears_the_mark_T7()
    {
        var r = New();
        Assert.Equal("Purchase.StageOrder", r.SetStage(PurchaseStageKey.RfqSent, true, null, null, null, Today, skip: true).Error.Code);

        SkipTo(r, PurchaseStageKey.WarehouseReceipt);
        Assert.All(r.Stages.Where(s => s.Key != PurchaseStageKey.WarehouseReceipt), s => Assert.True(s is { Done: true, Skipped: true }));

        Assert.True(r.SetStage(PurchaseStageKey.QualityControl, false, null, null, null, Today).IsSuccess);
        Assert.False(r.Stage(PurchaseStageKey.QualityControl).Skipped);
    }

    [Fact]
    public void Skipping_the_receipt_closes_the_request_T9()
    {
        var r = New();
        SkipTo(r, PurchaseStageKey.WarehouseReceipt);
        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.WarehouseReceipt, true, null, null, null, Today).Error.Code);

        Done(r, PurchaseStageKey.WarehouseReceipt, skip: true);

        Assert.True(r.IsReceived);
        Assert.False(r.HasReceipts);
        Assert.Equal("Purchase.Received", r.SetAwards([]).Error.Code);
    }

    [Fact]
    public void A_quote_offers_the_requested_quantity_unless_told_otherwise_T10()
    {
        var r = New();

        Assert.Equal(10, Offer(r, 50).OfferedQuantity);
        Assert.Equal(220, Offer(r, 50, 4).Total);
    }

    [Fact]
    public void Awards_stay_within_the_offer_and_the_requested_quantity_T12()
    {
        var r = New();
        var a = Offer(r, 10, 6);
        var b = Offer(r, 20, 10);

        Assert.Equal("Purchase.AwardQuantity", r.SetAwards([new(a.Id, 7)]).Error.Code);
        Assert.Equal("Purchase.AwardQuantity", r.SetAwards([new(a.Id, 6), new(b.Id, 5)]).Error.Code);
        Assert.Equal("Purchase.AwardQuantity", r.SetAwards([new(a.Id, 1), new(a.Id, 1)]).Error.Code);
        Assert.True(r.SetAwards([new(a.Id, 6), new(b.Id, 1)]).IsSuccess);
        Assert.Equal(3, r.UncoveredQuantity);
    }

    [Fact]
    public void The_request_summarises_its_awards()
    {
        var (r, a, _) = Split();

        Assert.Equal(a.SupplierId, r.SupplierId);
        Assert.Equal(14m, r.UnitPrice); // (6*10 + 4*20) / 10

        r.SetAwards([]);
        Assert.Null(r.SupplierId);
        Assert.Null(r.UnitPrice);
    }

    [Fact]
    public void An_issued_order_locks_its_awards_until_the_stage_reopens_T16()
    {
        var (r, a, b) = Split();
        r.SetOrder(a.Id, "PO-2026-001", Today, "");
        r.SetOrder(b.Id, "PO-2026-002", Today, "");
        r.SetOrder(a.Id, "PO-2026-009", Today.AddDays(1), "x");
        Assert.Equal("PO-2026-001", a.PoNumber);

        SkipTo(r, PurchaseStageKey.PoCreated);
        Done(r, PurchaseStageKey.PoCreated);

        Assert.Equal("Purchase.OrderIssued", r.SetAwards([new(a.QuoteId, 5), new(b.QuoteId, 4)]).Error.Code);
        Assert.Equal(
            "Purchase.OrderIssued",
            r.UpdateQuote(a.QuoteId, new QuoteData(11, 7, 20, "", "", null, Today, ContactChannel.Email, "")).Error.Code);

        r.SetStage(PurchaseStageKey.PoCreated, false, null, null, null, Today);
        Assert.True(r.SetAwards([new(a.QuoteId, 5), new(b.QuoteId, 4)]).IsSuccess);
    }

    [Fact]
    public void A_revised_eta_needs_a_reason_and_is_logged_T17()
    {
        var (r, a, b) = Split();
        r.SetAwardEta(a.Id, Today.AddDays(5), null, null);
        r.SetAwardEta(b.Id, Today.AddDays(9), null, null);
        SkipTo(r, PurchaseStageKey.LeadTime);
        Done(r, PurchaseStageKey.LeadTime);

        Assert.Equal("Purchase.EtaLocked", r.SetAwardEta(a.Id, Today.AddDays(6), null, null).Error.Code);
        Assert.Equal("Purchase.EtaReasonRequired", r.SetAwardEta(a.Id, Today.AddDays(5), Today.AddDays(8), " ").Error.Code);
        Assert.True(r.SetAwardEta(a.Id, Today.AddDays(5), Today.AddDays(8), "customs").IsSuccess);

        var revision = Assert.Single(r.EtaRevisions);
        Assert.Equal((Today.AddDays(5), Today.AddDays(8)), (revision.PreviousDate, revision.NewDate));
    }

    [Fact]
    public void The_request_is_late_when_any_award_on_its_way_is_late_T18()
    {
        var (r, a, b) = Split();
        r.SetAwardEta(a.Id, Today.AddDays(-3), null, null);
        r.SetAwardEta(b.Id, Today.AddDays(9), null, null);
        Assert.True(r.IsDelayedOn(Today));

        r.SetArrival(a.Id, Today, "");
        Assert.False(r.IsDelayedOn(Today));
        Assert.Equal(Today.AddDays(9), r.Eta);
    }

    [Fact]
    public void Delivery_stages_complete_once_every_award_finished_them_T19_T21()
    {
        var (r, a, b) = Split();
        SkipTo(r, PurchaseStageKey.Delivered);

        Assert.Equal("Purchase.StageBlocked", r.SetAwardQuality(a.Id, QualityResult.Passed, null, "", "", Today).Error.Code);
        Assert.Equal("Purchase.StageBlocked", r.Receive(a.Id, Today).Error.Code);

        r.SetArrival(a.Id, Today, "");
        r.SetAwardQuality(a.Id, QualityResult.Passed, null, "", "", Today);
        Assert.True(r.Receive(a.Id, Today).IsSuccess);
        Assert.False(r.Stage(PurchaseStageKey.Delivered).Done);
        Assert.Equal("Purchase.Received", r.SetArrival(a.Id, Today, "").Error.Code);
        Assert.Equal("Purchase.Started", r.EnsureDeletable().Error.Code);

        r.SetArrival(b.Id, Today, "");
        Assert.True(r.Stage(PurchaseStageKey.Delivered).Done);
        r.SetAwardQuality(b.Id, QualityResult.Passed, null, "", "", Today);
        Assert.True(r.Stage(PurchaseStageKey.QualityControl).Done);
        Assert.Equal(10m, r.ReceivedUnitPrice);
        Assert.True(r.Receive(b.Id, Today).IsSuccess);

        Assert.True(r.IsReceived);
        Assert.Equal(14m, r.ReceivedUnitPrice); // T23
    }

    [Fact]
    public void A_failed_check_blocks_the_receipt_even_when_the_quality_stage_is_skipped_T20()
    {
        var (r, a, b) = Split();
        SkipTo(r, PurchaseStageKey.WarehouseReceipt);

        r.SetAwardQuality(a.Id, QualityResult.Failed, null, "", "return it", Today);

        Assert.Equal("Purchase.StageBlocked", r.Receive(a.Id, Today).Error.Code);
        Assert.True(r.Receive(b.Id, Today).IsSuccess); // skipped stages lift arrival and quality
    }

    [Fact]
    public void Dates_recorded_on_the_request_move_to_the_first_award_T25()
    {
        var r = New(eta: Today.AddDays(4));
        r.SetQuality(QualityResult.Failed, "scratches");
        var quote = Offer(r, 10);

        r.SetAwards([new(quote.Id, 10)]);

        var award = Assert.Single(r.Awards);
        Assert.Equal((Today.AddDays(4), QualityResult.Failed), (award.Eta, award.QualityResult));
        Assert.Equal("Purchase.UseAward", r.SetQuality(QualityResult.Passed, "").Error.Code);
    }
}
