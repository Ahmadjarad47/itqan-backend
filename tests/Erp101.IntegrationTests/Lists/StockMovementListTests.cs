using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.Inventory;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The stock movement screens: filtered pages, grouped views and totals, all computed by the server.</summary>
[Collection(ApiCollection.Name)]
public sealed class StockMovementListTests(ApiFactory factory)
{
    [Fact]
    public async Task A_warehouse_filter_includes_its_sub_warehouses()
    {
        using var admin = await factory.AdminClientAsync();
        var (root, rootShelves, _) = await WarehouseAsync(admin);
        var (child, childShelves, _) = await WarehouseAsync(admin, parentId: root);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (root, rootShelves[0], 5, 2), (child, childShelves[0], 7, 3));

        var fromRoot = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&warehouseId={root}");
        var fromChild = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&warehouseId={child}");

        Assert.Equal(2, fromRoot.GetProperty("total").GetInt32());
        Assert.Equal(1, fromChild.GetProperty("total").GetInt32());
        Assert.Equal("kg", fromChild.GetProperty("items")[0].GetProperty("unit").GetString());
    }

    [Fact]
    public async Task In_and_out_leave_transfers_out_and_the_totals_match_the_movements()
    {
        using var admin = await factory.AdminClientAsync();
        var (material, warehouse, shelves) = await HistoryAsync(admin);

        var incoming = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&direction=in");
        var outgoing = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&direction=out");
        var transfers = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&type=transfer");
        var totals = await PageAsync(admin, $"/api/v1/stock/movements/totals?materialId={material}");

        Assert.Equal((2, 1, 2), (incoming.GetProperty("total").GetInt32(), outgoing.GetProperty("total").GetInt32(), transfers.GetProperty("total").GetInt32()));
        var moves = (await MovementsAsync(material)).Where(m => m.Type != StockMovementType.Transfer).ToList();
        Assert.Equal(moves.Count(m => m.Quantity > 0), totals.GetProperty("inCount").GetInt32());
        Assert.Equal(moves.Count(m => m.Quantity < 0), totals.GetProperty("outCount").GetInt32());
        Assert.Equal(moves.Where(m => m.Quantity > 0).Sum(m => m.Quantity * (m.UnitCost ?? 0)), totals.GetProperty("inValue").GetDecimal());
        Assert.Equal(-moves.Where(m => m.Quantity < 0).Sum(m => m.Quantity * (m.UnitCost ?? 0)), totals.GetProperty("outValue").GetDecimal());
    }

    [Theory]
    [InlineData("item")]
    [InlineData("day")]
    [InlineData("type")]
    [InlineData("document")]
    public async Task Grouped_views_add_up_every_matching_movement(string by)
    {
        using var admin = await factory.AdminClientAsync();
        var (material, _, _) = await HistoryAsync(admin);

        var groups = await PageAsync(admin, $"/api/v1/stock/movements/groups?by={by}&materialId={material}&pageSize=200");

        var moves = await MovementsAsync(material);
        decimal cost;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            cost = await db.Materials.Where(m => m.Id == material).Select(m => m.UnitCost).SingleAsync();
        }

        var items = groups.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(groups.GetProperty("total").GetInt32(), items.Count);
        Assert.Equal(moves.Count, items.Sum(g => g.GetProperty("count").GetInt32()));
        Assert.Equal(moves.Where(m => m.Quantity > 0).Sum(m => m.Quantity), items.Sum(g => g.GetProperty("inQuantity").GetDecimal()));
        Assert.Equal(-moves.Where(m => m.Quantity < 0).Sum(m => m.Quantity), items.Sum(g => g.GetProperty("outQuantity").GetDecimal()));
        Assert.Equal(
            Math.Round(moves.Sum(m => Math.Abs(m.Quantity) * (m.UnitCost ?? cost)), 2),
            Math.Round(items.Sum(g => g.GetProperty("value").GetDecimal()), 2));
    }

    [Fact]
    public async Task One_receipt_document_or_movement_can_be_read_on_its_own()
    {
        using var admin = await factory.AdminClientAsync();
        var (material, _, _) = await HistoryAsync(admin);

        var invoice = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&documentNo=INV-T");
        var partOfNumber = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&documentNo=INV");
        var one = invoice.GetProperty("items")[0].GetProperty("id").GetGuid();
        var byId = await PageAsync(admin, $"/api/v1/stock/movements?movementId={one}");

        Assert.Equal(1, invoice.GetProperty("total").GetInt32());
        Assert.Equal(0, partOfNumber.GetProperty("total").GetInt32()); // the whole number, not a part of it
        Assert.Equal(1, byId.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task An_unknown_grouping_is_400()
    {
        using var admin = await factory.AdminClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/stock/movements/groups?by=colour"))).StatusCode);
    }

    /// <summary>A card with an opening receipt, a second receipt, an issue and a transfer between two shelves.</summary>
    private static async Task<(Guid Material, Guid Warehouse, Guid[] Shelves)> HistoryAsync(HttpClient admin)
    {
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, etag, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 20, 2));
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(admin, material, warehouse, shelves[0], 10, 5)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await IssueAsync(admin, material, warehouse, shelves[0], 4)).StatusCode);
        var transfer = await admin.PostAsJsonAsync(U("/api/v1/stock/transfers"), new
        {
            materialId = material, from = new { warehouseId = warehouse, shelfId = shelves[0] }, to = new { warehouseId = warehouse, shelfId = shelves[1] },
            quantity = 3, date = Today, reference = "نقل اختبار",
        });
        Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);
        return (material, warehouse, shelves);
    }

    private async Task<List<StockMovement>> MovementsAsync(Guid material)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.StockMovements.AsNoTracking().Where(m => m.MaterialId == material).ToListAsync();
    }

    private static async Task<JsonElement> PageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }
}
