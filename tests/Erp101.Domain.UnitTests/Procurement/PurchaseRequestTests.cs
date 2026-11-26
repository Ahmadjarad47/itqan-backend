using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;

namespace Erp101.Domain.UnitTests.Procurement;

public sealed class PurchaseRequestTests
{
    private static readonly DateOnly Today = new(2026, 11, 26);
    private static readonly Guid SupplierA = Guid.CreateVersion7();
    private static readonly Guid SupplierB = Guid.CreateVersion7();

    private static PurchaseData Data(DateOnly? eta = null, Guid? warehouseId = null) =>
        new("Bearing", 10, UnitOfMeasure.Pcs, PurchasePriority.Normal, warehouseId, eta, null);

    private static QuoteData Quote(decimal price = 50, decimal shipping = 20) =>
        new(price, 7, shipping, "30 days", "1 year", null, Today, ContactChannel.Email, "");

    private static PurchaseRequest New(Guid? nodeId = null, Guid? materialId = null) =>
        PurchaseRequest.Open("PR-2026-001", nodeId is null ? null : Guid.CreateVersion7(), nodeId, materialId, Data());

    private static void Done(PurchaseRequest r, PurchaseStageKey key, DateOnly? date = null, DateOnly? start = null)
    {
        var result = r.SetStage(key, true, date, start, null, Today);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code + ": " + result.Error.Description : "");
    }

    /// <summary>Walks a request up to (not including) <paramref name="until"/> with everything the stages need.</summary>
    private static PurchaseRequest Ready(PurchaseStageKey until)
    {
        var r = PurchaseRequest.Open("PR-2026-001", null, null, null, Data(Today.AddDays(5), Guid.CreateVersion7()));
        r.AddContact(SupplierA, Today, ContactChannel.Email, Today.AddDays(2), "");
        var quote = r.AddQuote(SupplierA, Quote()).Value;
        r.ChooseQuote(quote.Id);
        r.SetQuality(QualityResult.Passed, "");
        foreach (var key in Enum.GetValues<PurchaseStageKey>().TakeWhile(k => k < until))
        {
            Done(r, key, Today, key == PurchaseStageKey.MarketResearch ? Today.AddDays(-3) : null);
        }

        return r;
    }

    [Fact]
    public void A_new_request_has_ten_open_stages_and_a_kind_from_its_links()
    {
        var component = New(nodeId: Guid.CreateVersion7());
        var supply = New(materialId: Guid.CreateVersion7());
        var standalone = New();

        Assert.Equal(10, component.Stages.Count);
        Assert.Equal(0, component.CurrentStageIndex);
        Assert.Equal(PurchaseKind.Component, component.Kind);
        Assert.Equal(PurchaseKind.Supply, supply.Kind);
        Assert.Equal(PurchaseKind.Standalone, standalone.Kind);
        Assert.False(standalone.IsStarted);
    }

    [Fact]
    public void Numbers_continue_after_the_years_highest_R1()
    {
        Assert.Equal("PR-2026-001", PurchaseNumbers.Next(2026, []));
        Assert.Equal("PR-2026-008", PurchaseNumbers.Next(2026, ["PR-2026-007", "PR-2026-003", "PR-2025-099", "junk"]));
        Assert.Equal("PR-2027-001", PurchaseNumbers.Next(2027, ["PR-2026-007"]));
    }

    [Fact]
    public void Stages_advance_in_order_and_reopen_only_from_the_end_R3()
    {
        var r = New();

        Assert.Equal("Purchase.StageOrder", r.SetStage(PurchaseStageKey.MarketResearch, true, null, Today, null, Today).Error.Code);
        Done(r, PurchaseStageKey.TechnicalInfo);
        Done(r, PurchaseStageKey.MarketResearch, start: Today.AddDays(-2));

        Assert.Equal("Purchase.StageOrder", r.SetStage(PurchaseStageKey.TechnicalInfo, false, null, null, null, Today).Error.Code);
        Assert.True(r.SetStage(PurchaseStageKey.MarketResearch, false, null, null, null, Today).IsSuccess);
        Assert.True(r.SetStage(PurchaseStageKey.TechnicalInfo, false, null, null, null, Today).IsSuccess);
        Assert.False(r.IsStarted);
    }

    [Fact]
    public void Stage_preconditions_say_what_is_missing_R4()
    {
        var r = New();
        Done(r, PurchaseStageKey.TechnicalInfo);

        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.MarketResearch, true, null, null, null, Today).Error.Code);
        Done(r, PurchaseStageKey.MarketResearch, start: Today);

        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.RfqSent, true, null, null, null, Today).Error.Code);
        r.AddContact(SupplierA, Today, ContactChannel.Phone, null, "");
        Done(r, PurchaseStageKey.RfqSent);

        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.OptionsPresented, true, null, null, null, Today).Error.Code);
        var quote = r.AddQuote(SupplierA, Quote()).Value;
        Done(r, PurchaseStageKey.OptionsPresented);

        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.McdmDecision, true, null, null, null, Today).Error.Code);
        r.ChooseQuote(quote.Id);
        Done(r, PurchaseStageKey.McdmDecision);
        Done(r, PurchaseStageKey.PoCreated);

        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.LeadTime, true, null, null, null, Today).Error.Code);
        r.Update(Data(Today.AddDays(7)));
        Done(r, PurchaseStageKey.LeadTime);
        Done(r, PurchaseStageKey.Delivered);

        Assert.Equal("Purchase.StageBlocked", r.SetStage(PurchaseStageKey.QualityControl, true, null, null, null, Today).Error.Code);
    }

    [Fact]
    public void Completing_without_a_date_uses_today_and_reopening_keeps_it_R5()
    {
        var r = New();
        Done(r, PurchaseStageKey.TechnicalInfo);
        Assert.Equal(Today, r.Stage(PurchaseStageKey.TechnicalInfo).Date);

        r.SetStage(PurchaseStageKey.TechnicalInfo, false, null, null, null, Today.AddDays(3));
        Assert.Equal(Today, r.Stage(PurchaseStageKey.TechnicalInfo).Date);

        r.SetStage(PurchaseStageKey.TechnicalInfo, true, Today.AddDays(1), null, "sent", Today.AddDays(3));
        Assert.Equal(Today.AddDays(1), r.Stage(PurchaseStageKey.TechnicalInfo).Date);
        Assert.Equal("sent", r.Stage(PurchaseStageKey.TechnicalInfo).Note);
    }

    [Fact]
    public void A_quote_marks_its_suppliers_contacts_replied_R6()
    {
        var r = New();
        var a = r.AddContact(SupplierA, Today, ContactChannel.Email, Today.AddDays(-1), "").Value;
        var b = r.AddContact(SupplierB, Today, ContactChannel.Email, Today.AddDays(-1), "").Value;
        Assert.True(a.IsOverdueOn(Today));

        r.AddQuote(SupplierA, Quote());

        Assert.True(a.Replied);
        Assert.False(a.IsOverdueOn(Today));
        Assert.False(b.Replied);
        Assert.True(b.IsOverdueOn(Today));
    }

    [Fact]
    public void Choosing_a_quote_sets_supplier_and_price_and_follows_edits_and_removal_R7()
    {
        var r = New();
        var cheap = r.AddQuote(SupplierA, Quote(40)).Value;
        var other = r.AddQuote(SupplierB, Quote(55)).Value;

        r.ChooseQuote(cheap.Id);
        Assert.Equal(SupplierA, r.SupplierId);
        Assert.Equal(40, r.UnitPrice);

        r.UpdateQuote(other.Id, Quote(10));
        Assert.Equal(40, r.UnitPrice);
        r.UpdateQuote(cheap.Id, Quote(45));
        Assert.Equal(45, r.UnitPrice);

        Assert.True(r.RemoveQuote(cheap.Id).IsSuccess);
        Assert.Null(r.SupplierId);
        Assert.Null(r.UnitPrice);
        Assert.Null(r.ChosenQuoteId);
        Assert.Equal("Purchase.QuoteNotFound", r.ChooseQuote(cheap.Id).Error.Code);
    }

    [Fact]
    public void The_decided_supplier_cannot_be_removed_while_the_decision_stage_is_done()
    {
        var r = Ready(PurchaseStageKey.PoCreated);
        var chosen = r.ChosenQuoteId!.Value;

        Assert.Equal("Purchase.StageBlocked", r.RemoveQuote(chosen).Error.Code);
    }

    [Fact]
    public void Quote_totals_add_shipping_to_price_times_quantity()
    {
        var r = New();
        var quote = r.AddQuote(SupplierA, Quote(50, 20)).Value;

        Assert.Equal(520, quote.TotalFor(r.Quantity));
    }

    [Fact]
    public void Mcdm_scores_follow_the_weighted_sum_and_rank_best_first_R8()
    {
        var r = New();
        var a = r.AddQuote(SupplierA, Quote(40)).Value;
        var b = r.AddQuote(SupplierB, Quote(55)).Value;
        var matrix = McdmMatrix.Default with
        {
            Scores = new Dictionary<Guid, IReadOnlyDictionary<string, int>>
            {
                [a.Id] = new Dictionary<string, int> { ["price"] = 10, ["quality"] = 5, ["delivery"] = 5, ["reliability"] = 10 },
                [b.Id] = new Dictionary<string, int> { ["price"] = 5, ["quality"] = 10, ["delivery"] = 10, ["reliability"] = 10 },
            },
        };

        Assert.True(r.SetMcdm(matrix).IsSuccess);
        var scores = r.Mcdm.Evaluate(r.Quotes.Select(q => q.Id)).ToDictionary(s => s.QuoteId);

        // a: (35*1 + 30*.5 + 20*.5 + 15*1) / 100 = 75; b: (35*.5 + 30 + 20 + 15) / 100 = 82.5
        Assert.Equal(75m, scores[a.Id].Score);
        Assert.Equal(82.5m, scores[b.Id].Score);
        Assert.Equal(2, scores[a.Id].Rank);
        Assert.Equal(1, scores[b.Id].Rank);
    }

    [Fact]
    public void Mcdm_weights_are_normalised_and_equal_scores_share_a_rank()
    {
        var r = New();
        var a = r.AddQuote(SupplierA, Quote()).Value;
        var b = r.AddQuote(SupplierB, Quote()).Value;
        var row = new Dictionary<string, int> { ["x"] = 8 };
        var matrix = new McdmMatrix(
            [new McdmCriterion("x", "X", 3), new McdmCriterion("y", "Y", 1)],
            new Dictionary<Guid, IReadOnlyDictionary<string, int>> { [a.Id] = row, [b.Id] = row });

        r.SetMcdm(matrix);
        var scores = r.Mcdm.Evaluate(r.Quotes.Select(q => q.Id));

        Assert.All(scores, s => Assert.Equal(60m, s.Score)); // (3 * .8) / 4 * 100
        Assert.All(scores, s => Assert.Equal(1, s.Rank));
    }

    [Theory]
    [InlineData(0, 10, "price")]       // weight must be above zero
    [InlineData(35, 11, "price")]      // score above 10
    [InlineData(35, -1, "price")]      // score below 0
    [InlineData(35, 5, "missing")]     // unknown criterion
    public void Invalid_mcdm_matrices_are_refused_R8(int weight, int score, string criterion)
    {
        var r = New();
        var a = r.AddQuote(SupplierA, Quote()).Value;
        var matrix = new McdmMatrix(
            [new McdmCriterion("price", "Price", weight)],
            new Dictionary<Guid, IReadOnlyDictionary<string, int>> { [a.Id] = new Dictionary<string, int> { [criterion] = score } });

        Assert.Equal("Purchase.McdmInvalid", r.SetMcdm(matrix).Error.Code);
    }

    [Fact]
    public void Mcdm_scores_of_unknown_quotes_and_duplicate_criteria_are_refused_R8()
    {
        var r = New();
        var unknown = new McdmMatrix(
            McdmMatrix.Default.Criteria,
            new Dictionary<Guid, IReadOnlyDictionary<string, int>> { [Guid.CreateVersion7()] = new Dictionary<string, int>() });
        var duplicate = new McdmMatrix([new McdmCriterion("a", "A", 1), new McdmCriterion("a", "B", 1)], new Dictionary<Guid, IReadOnlyDictionary<string, int>>());

        Assert.Equal("Purchase.McdmInvalid", r.SetMcdm(unknown).Error.Code);
        Assert.Equal("Purchase.McdmInvalid", r.SetMcdm(duplicate).Error.Code);
    }

    [Fact]
    public void Removing_a_quote_drops_its_mcdm_scores()
    {
        var r = New();
        var a = r.AddQuote(SupplierA, Quote()).Value;
        r.SetMcdm(McdmMatrix.Default with
        {
            Scores = new Dictionary<Guid, IReadOnlyDictionary<string, int>> { [a.Id] = new Dictionary<string, int> { ["price"] = 9 } },
        });

        r.RemoveQuote(a.Id);

        Assert.Empty(r.Mcdm.Scores);
    }

    [Fact]
    public void Failed_quality_needs_a_corrective_action_and_passing_clears_it_R14()
    {
        var r = New();

        Assert.Equal("Purchase.CorrectiveActionRequired", r.SetQuality(QualityResult.Failed, "  ").Error.Code);
        Assert.True(r.SetQuality(QualityResult.Failed, "return to supplier").IsSuccess);
        Assert.Equal("return to supplier", r.CorrectiveAction);

        r.SetQuality(QualityResult.Passed, "ignored");
        Assert.Equal(string.Empty, r.CorrectiveAction);
    }

    [Fact]
    public void Receipt_needs_a_passed_result_and_a_destination_warehouse_R4()
    {
        var failed = Ready(PurchaseStageKey.WarehouseReceipt);
        failed.SetQuality(QualityResult.Failed, "scratches");
        Assert.Equal("Purchase.StageBlocked", failed.SetStage(PurchaseStageKey.WarehouseReceipt, true, null, null, null, Today).Error.Code);

        var noWarehouse = Ready(PurchaseStageKey.WarehouseReceipt);
        noWarehouse.Update(Data(Today.AddDays(5), warehouseId: null));
        Assert.Equal("Purchase.StageBlocked", noWarehouse.SetStage(PurchaseStageKey.WarehouseReceipt, true, null, null, null, Today).Error.Code);

        var ok = Ready(PurchaseStageKey.WarehouseReceipt);
        Assert.True(ok.SetStage(PurchaseStageKey.WarehouseReceipt, true, null, null, null, Today).IsSuccess);
        Assert.True(ok.IsCompleted);
        Assert.Equal(100, ok.Progress);
        Assert.Equal(10, ok.CurrentStageIndex);
    }

    [Fact]
    public void A_received_request_is_frozen_and_the_receipt_cannot_be_reopened_R10()
    {
        var r = Ready(PurchaseStageKey.WarehouseReceipt);
        Done(r, PurchaseStageKey.WarehouseReceipt);

        Assert.Equal("Purchase.Received", r.SetStage(PurchaseStageKey.WarehouseReceipt, false, null, null, null, Today).Error.Code);
        Assert.Equal("Purchase.Received", r.Update(Data(Today)).Error.Code);
        Assert.Equal("Purchase.Received", r.AddQuote(SupplierB, Quote()).Error.Code);
        Assert.Equal("Purchase.Received", r.SetQuality(QualityResult.Failed, "x").Error.Code);
    }

    [Fact]
    public void Only_unstarted_requests_are_deletable_R11()
    {
        var r = New();
        Assert.True(r.EnsureDeletable().IsSuccess);

        Done(r, PurchaseStageKey.TechnicalInfo);
        Assert.Equal("Purchase.Started", r.EnsureDeletable().Error.Code);
    }

    [Fact]
    public void Unlinking_clears_component_and_project_R12()
    {
        var r = New(nodeId: Guid.CreateVersion7());
        Assert.NotNull(r.ProjectId);

        r.Unlink();

        Assert.Null(r.NodeId);
        Assert.Null(r.ProjectId);
        Assert.Equal(PurchaseKind.Standalone, r.Kind);
    }

    [Fact]
    public void Derived_values_follow_the_stages()
    {
        var r = New();
        r.Update(Data(Today.AddDays(-2)));
        Done(r, PurchaseStageKey.TechnicalInfo);
        Done(r, PurchaseStageKey.MarketResearch, Today, Today.AddDays(-4));

        Assert.Equal(4, r.ResearchDays(Today.AddDays(30)));
        Assert.True(r.IsDelayedOn(Today));
        Assert.Equal(2, r.EtaDelayDays(Today));
        Assert.Equal(20, r.Progress);

        r.AddContact(SupplierA, Today, ContactChannel.Email, null, "");
        Done(r, PurchaseStageKey.RfqSent);
        Assert.True(r.IsAwaitingQuotes);
    }

    [Fact]
    public void Every_change_bumps_the_revision_so_the_etag_covers_children()
    {
        var r = New();
        var before = r.Revision;

        r.AddContact(SupplierA, Today, ContactChannel.Email, null, "");
        r.AddQuote(SupplierA, Quote());

        Assert.Equal(before + 2, r.Revision);
    }
}
