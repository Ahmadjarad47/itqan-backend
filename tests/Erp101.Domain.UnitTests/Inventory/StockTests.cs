using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Domain.UnitTests.Inventory;

public sealed class StockTests
{
    private static readonly DateOnly Later = new(2100, 1, 1);

    private static readonly DateOnly Day = new(2026, 11, 1);
    private static readonly Guid Store = Guid.CreateVersion7();
    private static readonly Guid Shelf1 = Guid.CreateVersion7();
    private static readonly Guid Shelf2 = Guid.CreateVersion7();

    private static Material Card(CostMethod method) => Material.Create(
        new MaterialCard("ST-1", "صاج", MaterialKind.Raw, UnitOfMeasure.Kg, 0, 0, null, null, method, MarginType.Percent, 10, ""), 0);

    private static StockMovement Receive(Material m, decimal qty, decimal cost, int day, Guid? shelf = null) =>
        StockMovement.Receipt(m.Id, Store, shelf ?? Shelf1, qty, cost, Day.AddDays(day), DateTimeOffset.UtcNow, ReceiptSource.Invoice, "INV", "", null);

    private static StockMovement Issue(Material m, decimal qty, int day, Guid? shelf = null) =>
        StockMovement.Outgoing(m.Id, StockMovementType.Issue, Store, shelf ?? Shelf1, qty, Day.AddDays(day), DateTimeOffset.UtcNow, "MR", "صرف", null);

    private static List<StockMovement> Post(Material m, List<StockMovement> history, params StockMovement[] movements)
    {
        Assert.True(StockPosting.Post(m, history, movements, Later).IsSuccess);
        history.AddRange(movements);
        return history;
    }

    [Fact]
    public void Fifo_charges_the_oldest_lots_first_S4()
    {
        var m = Card(CostMethod.Fifo);
        var history = Post(m, [], Receive(m, 10, 2, 0));
        Post(m, history, Receive(m, 10, 3, 1));
        var issue = Issue(m, 15, 2);

        Post(m, history, issue);

        Assert.Equal(35m / 15, issue.UnitCost!.Value, 3);
        Assert.Equal(5, m.Stock);
        Assert.Equal(3, m.UnitCost);
    }

    [Fact]
    public void Average_charges_the_weighted_average_S4()
    {
        var m = Card(CostMethod.Average);
        var history = Post(m, [], Receive(m, 10, 2, 0), Receive(m, 10, 3, 1));
        var issue = Issue(m, 15, 2);

        Post(m, history, issue);

        Assert.Equal(2.5m, issue.UnitCost);
        Assert.Equal(2.5m, m.UnitCost);
        Assert.Equal(2.75m, m.SellingPrice);
    }

    [Fact]
    public void Stock_never_goes_negative_on_a_location_S2()
    {
        var m = Card(CostMethod.Average);
        var history = Post(m, [], Receive(m, 10, 2, 0));

        var result = StockPosting.Post(m, history, [Issue(m, 11, 1)], Later);

        Assert.Equal("Stock.Insufficient", result.Error.Code);
        Assert.Equal(10, m.Stock);
    }

    [Fact]
    public void Without_a_location_the_fullest_ones_are_used_first()
    {
        var m = Card(CostMethod.Average);
        Post(m, [], Receive(m, 4, 1, 0, Shelf1), Receive(m, 9, 1, 0, Shelf2));

        var legs = m.PlanDeduction(11)!;

        Assert.Equal([(Store, (Guid?)Shelf2, 9m), (Store, (Guid?)Shelf1, 2m)], legs);
        Assert.Null(m.PlanDeduction(14));
    }

    [Fact]
    public void A_transfer_moves_quantity_without_changing_the_cost_S6()
    {
        var m = Card(CostMethod.Fifo);
        var history = Post(m, [], Receive(m, 10, 2, 0));
        var transfer = Guid.CreateVersion7();

        Post(m, history,
            StockMovement.TransferLeg(m.Id, transfer, Store, Shelf1, -4, Day.AddDays(1), DateTimeOffset.UtcNow, ""),
            StockMovement.TransferLeg(m.Id, transfer, Store, Shelf2, 4, Day.AddDays(1), DateTimeOffset.UtcNow, ""));

        Assert.Equal(6, m.QuantityAt(Store, Shelf1));
        Assert.Equal(4, m.QuantityAt(Store, Shelf2));
        Assert.Equal(10, m.Stock);
        Assert.Equal(2, m.UnitCost);
    }

    [Fact]
    public void Lots_keep_their_expiry_dates()
    {
        var m = Card(CostMethod.Fifo);
        var receipt = StockMovement.Receipt(m.Id, Store, Shelf1, 5, 2, Day, DateTimeOffset.UtcNow, ReceiptSource.Invoice, "INV-1", "", Day.AddDays(30));

        var ledger = StockLedger.Build([receipt], CostMethod.Fifo, 0);

        Assert.Equal(Day.AddDays(30), Assert.Single(ledger.Lots).ExpiryDate);
        Assert.Equal(10, ledger.Value);
    }

    [Theory]
    [InlineData(0, 10, 0, StockLevel.Empty)]
    [InlineData(5, 10, 0, StockLevel.Low)]
    [InlineData(50, 10, 40, StockLevel.Over)]
    [InlineData(20, 10, 40, StockLevel.Ok)]
    [InlineData(0, 0, 0, StockLevel.Ok)]
    public void Stock_level(decimal stock, decimal min, decimal max, StockLevel expected)
    {
        Assert.Equal(expected, StockLevels.Of(stock, min, max));
    }

    [Fact]
    public void Suggested_item_codes_take_the_first_free_number_M1()
    {
        Assert.Equal("RAW-MEC-0002", ItemCodes.Suggest(["RAW", "mec"], new HashSet<string> { "RAW-MEC-0001", "RAW-MEC-0003" }));
        Assert.Equal("ITM-0001", ItemCodes.Suggest([null, ""], new HashSet<string>()));
    }

    [Fact]
    public void Similar_names_are_found_M2()
    {
        Assert.Equal(1, TextMatching.Score("صاج فولاذي", "صاج فولاذي ST37 سماكة 10 مم", ""));
        Assert.True(TextMatching.Score("صاج فولاذ 10 مم", "صاج فولاذي ST37 سماكة 10 مم", "") >= 0.5m);
        Assert.Equal("اله ماء", TextMatching.Normalize("آلة  ماءٌ"));
    }

    [Fact]
    public void A_shared_word_alone_is_not_a_full_match_and_one_digit_numbers_count_M2()
    {
        // "صاج 3": the 3 mm sheet matches all of it, a 2 mm stainless sheet only the word "صاج".
        Assert.Equal(1, TextMatching.Score("صاج 3", "صاج فولاذي ST37 سماكة 3 مم", ""));
        Assert.Equal(0.5m, TextMatching.Score("صاج 3", "صاج ستانلس 304 سماكة 2 مم", ""));
        Assert.Equal(0m, TextMatching.Score("قرص قص", "كابل نحاسي 2.5 مم²", ""));
    }

    [Fact]
    public void Shelves_in_a_range_skip_used_codes_W5()
    {
        var warehouse = Warehouse.Create("WH-MET", "مستودع المعادن", "", "", null, null);
        warehouse.AddShelf("MET-01", "");
        warehouse.AddShelf("MET-02", "");

        var added = warehouse.AddShelfRange("met", 3).Value;

        Assert.Equal(["MET-03", "MET-04", "MET-05"], added.Select(s => s.Code));
        Assert.Equal("Shelf.CodeTaken", warehouse.AddShelf("met-01", "").Error.Code);
        Assert.Equal("Shelf.InvalidCount", warehouse.AddShelfRange("X", 51).Error.Code);
    }
}
