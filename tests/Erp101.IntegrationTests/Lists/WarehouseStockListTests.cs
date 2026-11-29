using System.Net;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The stock of one warehouse, one row per card and place: paged, searched and totalled by the server.</summary>
[Collection(ApiCollection.Name)]
public sealed class WarehouseStockListTests(ApiFactory factory)
{
    [Fact]
    public async Task Pages_hold_one_row_per_card_and_place_and_the_value_covers_every_page()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (child, childShelves, _) = await WarehouseAsync(admin, parentId: warehouse);
        var (first, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 2, 5), (warehouse, shelves[1], 3, 5));
        var (second, _, _) = await MaterialAsync(admin, "fifo", (child, childShelves[0], 4, 10));

        var one = await StockAsync(admin, warehouse, "pageSize=2");
        var two = await StockAsync(admin, warehouse, "pageSize=2&page=2");
        var own = await StockAsync(admin, warehouse, "includeChildren=false");

        Assert.Equal(3, one.GetProperty("page").GetProperty("total").GetInt32());
        Assert.Equal(65m, one.GetProperty("stockValue").GetDecimal());
        Assert.Equal(65m, two.GetProperty("stockValue").GetDecimal());
        var rows = Rows(one).Concat(Rows(two)).ToList();
        Assert.Equal(3, rows.Select(r => (Card(r), r.GetProperty("shelfId").GetGuid())).Distinct().Count());
        Assert.Equal(2, rows.Count(r => Card(r) == first));
        var inChild = rows.Single(r => Card(r) == second);
        Assert.Equal((child, 4m, 10m, 40m), (inChild.GetProperty("warehouseId").GetGuid(), Number(inChild, "quantity"), Number(inChild, "unitCost"), Number(inChild, "value")));
        Assert.Equal((2, 25m), (own.GetProperty("page").GetProperty("total").GetInt32(), own.GetProperty("stockValue").GetDecimal()));
    }

    [Fact]
    public async Task One_shelf_or_one_card_can_be_picked_and_the_level_follows_the_whole_card()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (_, _, body) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 2, 5), (warehouse, shelves[1], 3, 5));
        await MaterialAsync(admin, "fifo", (warehouse, shelves[1], 7, 1));
        var code = body.GetProperty("code").GetString()!;

        var shelf = await StockAsync(admin, warehouse, $"shelfId={shelves[1]}");
        var card = await StockAsync(admin, warehouse, $"q={code}");

        Assert.Equal((2, 22m), (shelf.GetProperty("page").GetProperty("total").GetInt32(), shelf.GetProperty("stockValue").GetDecimal()));
        Assert.Equal((2, 25m), (card.GetProperty("page").GetProperty("total").GetInt32(), card.GetProperty("stockValue").GetDecimal()));
        Assert.All(Rows(card), r => Assert.Equal("ok", r.GetProperty("level").GetString()));
    }

    [Fact]
    public async Task Shelf_usage_counts_the_cards_and_quantity_on_each_shelf()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin, shelves: 3);
        await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 2, 1), (warehouse, shelves[1], 3, 1));
        await MaterialAsync(admin, "fifo", (warehouse, shelves[1], 7, 1));

        var response = await admin.GetAsync(U($"/api/v1/warehouses/{warehouse}/shelves/usage"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var usage = (await response.JsonAsync()).EnumerateArray()
            .ToDictionary(u => u.GetProperty("shelfId").GetGuid(), u => (u.GetProperty("items").GetInt32(), Number(u, "quantity")));
        Assert.Equal(2, usage.Count); // an unused shelf is not listed
        Assert.Equal((1, 2m), usage[shelves[0]]);
        Assert.Equal((2, 10m), usage[shelves[1]]);
    }

    [Theory]
    [InlineData("stock")]
    [InlineData("shelves/usage")]
    public async Task An_unknown_warehouse_is_404(string resource)
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.GetAsync(U($"/api/v1/warehouses/{Guid.NewGuid()}/{resource}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_page_of_stock_does_not_query_once_per_row()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        for (var i = 0; i < 6; i++)
        {
            await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        }

        var one = await factory.Queries.MeasureAsync(() => StockAsync(admin, warehouse, "pageSize=1"));
        var all = await factory.Queries.MeasureAsync(() => StockAsync(admin, warehouse, "pageSize=6"));

        Assert.Equal(one, all);
    }

    private static async Task<JsonElement> StockAsync(HttpClient client, Guid warehouse, string query)
    {
        var response = await client.GetAsync(U($"/api/v1/warehouses/{warehouse}/stock?{query}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    private static List<JsonElement> Rows(JsonElement stock) => [.. stock.GetProperty("page").GetProperty("items").EnumerateArray()];

    private static Guid Card(JsonElement row) => row.GetProperty("materialId").GetGuid();

    private static decimal Number(JsonElement row, string name) => row.GetProperty(name).GetDecimal();
}
