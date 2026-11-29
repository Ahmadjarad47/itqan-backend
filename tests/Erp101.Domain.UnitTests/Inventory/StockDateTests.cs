using Erp101.Domain.Procurement;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Domain.UnitTests.Inventory;

/// <summary>Security: a movement's date can neither be in the future nor make stock leave before it arrived.</summary>
public sealed class StockDateTests
{
    private static readonly Guid Store = Guid.CreateVersion7();
    private static readonly DateOnly Today = new(2026, 5, 10);
    private static readonly DateTimeOffset Recorded = new(2026, 5, 10, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_movement_dated_after_today_is_refused()
    {
        var card = Card();

        var result = StockPosting.Post(card, [], [Receipt(card, 5, Today.AddDays(1), 0)], Today);

        Assert.Equal("Stock.FutureDate", result.Error.Code);
        Assert.Equal(0, card.Stock);
    }

    [Fact]
    public void A_backdated_issue_is_allowed_when_the_stock_was_there()
    {
        var card = Card();
        var history = Posted(card, [], Receipt(card, 10, Today.AddDays(-5), 0));
        var issue = Issue(card, 4, Today.AddDays(-2), 1);

        Assert.True(StockPosting.Post(card, history, [issue], Today).IsSuccess);
        Assert.Equal(3m, issue.UnitCost); // the cost of the lot, not zero
    }

    [Fact]
    public void An_issue_dated_before_the_receipt_is_refused()
    {
        var card = Card();
        var history = Posted(card, [], Receipt(card, 10, Today.AddDays(-5), 0));

        var result = StockPosting.Post(card, history, [Issue(card, 1, Today.AddDays(-6), 1)], Today);

        Assert.Equal("Stock.InsufficientAsOf", result.Error.Code);
        Assert.Equal(10, card.Stock);
    }

    [Fact]
    public void A_backdated_issue_cannot_take_what_a_later_issue_already_took()
    {
        var card = Card();
        var history = Posted(card, [], Receipt(card, 10, Today.AddDays(-5), 0));
        history = Posted(card, history, Issue(card, 8, Today.AddDays(-1), 1));
        history = Posted(card, history, Receipt(card, 20, Today, 2));

        // Today's balance is 22, but between day -3 and day -1 only 2 of the first lot are free.
        var result = StockPosting.Post(card, history, [Issue(card, 5, Today.AddDays(-3), 3)], Today);

        Assert.Equal("Stock.InsufficientAsOf", result.Error.Code);
    }

    [Fact]
    public void Two_outgoing_movements_in_one_posting_are_checked_together()
    {
        var card = Card();
        var history = Posted(card, [], Receipt(card, 10, Today.AddDays(-5), 0));
        history = Posted(card, history, Receipt(card, 10, Today, 1));

        var result = StockPosting.Post(card, history, [Issue(card, 7, Today.AddDays(-2), 2), Issue(card, 7, Today.AddDays(-2), 3)], Today);

        Assert.Equal("Stock.InsufficientAsOf", result.Error.Code);
    }

    [Theory]
    [InlineData(1001)]
    [InlineData(0)]
    public void A_criterion_weight_outside_the_range_is_refused(int weight)
    {
        var matrix = new McdmMatrix([new McdmCriterion("a", "A", weight)], new Dictionary<Guid, IReadOnlyDictionary<string, int>>());

        Assert.True(matrix.Validate(new HashSet<Guid>()).IsFailure);
    }

    [Fact]
    public void Huge_weights_saved_earlier_do_not_overflow_the_score()
    {
        var quote = Guid.CreateVersion7();
        var matrix = new McdmMatrix(
            [new McdmCriterion("a", "A", decimal.MaxValue), new McdmCriterion("b", "B", decimal.MaxValue)],
            new Dictionary<Guid, IReadOnlyDictionary<string, int>> { [quote] = new Dictionary<string, int> { ["a"] = 10, ["b"] = 10 } });

        Assert.Equal(100m, matrix.Evaluate([quote]).Single().Score);
    }

    private static Material Card() => Material.Create(
        new MaterialCard("ST-9", "Card", MaterialKind.Raw, UnitOfMeasure.Kg, 0, 0, null, null, CostMethod.Fifo, MarginType.Percent, 10, ""), 0);

    private static List<StockMovement> Posted(Material card, List<StockMovement> history, StockMovement movement)
    {
        Assert.True(StockPosting.Post(card, history, [movement], Today).IsSuccess);
        return [.. history, movement];
    }

    private static StockMovement Receipt(Material card, decimal quantity, DateOnly date, int order) => StockMovement.Receipt(
        card.Id, Store, null, quantity, 3, date, Recorded.AddMinutes(order), ReceiptSource.Invoice, "D", "", null);

    private static StockMovement Issue(Material card, decimal quantity, DateOnly date, int order) => StockMovement.Outgoing(
        card.Id, StockMovementType.Issue, Store, null, quantity, date, Recorded.AddMinutes(order), "", "r", null);
}
