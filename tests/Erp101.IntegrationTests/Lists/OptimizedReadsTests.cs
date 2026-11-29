using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Infrastructure.Persistence;
using Erp101.IntegrationTests.Infrastructure;
using Erp101.IntegrationTests.Procurement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>
/// The reads that were moved into the database or cached for large datasets must answer exactly as before: same order,
/// same filter results, same counts, and never a value from before the last change.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class OptimizedReadsTests(ApiFactory factory)
{
    [Fact]
    public async Task Cards_are_ordered_by_code_with_numbers_compared_as_numbers()
    {
        using var admin = await factory.AdminClientAsync();
        var prefix = Unique("NAT");
        foreach (var suffix in new[] { "100", "9", "b-1", "10", "A-2", "009A" })
        {
            await CardAsync(admin, $"{prefix}-{suffix}");
        }

        var codes = (await ItemsAsync(admin, $"/api/v1/materials?q={prefix}")).Select(m => m.GetProperty("code").GetString()![(prefix.Length + 1)..]);
        var secondPage = (await ItemsAsync(admin, $"/api/v1/materials?q={prefix}&pageSize=2&page=2")).Select(m => m.GetProperty("code").GetString()![(prefix.Length + 1)..]);

        Assert.Equal(["9", "009A", "10", "100", "A-2", "B-1"], codes); // codes are stored upper-cased
        Assert.Equal(["10", "100"], secondPage);
    }

    [Fact]
    public async Task The_level_filter_matches_the_level_of_every_card()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var prefix = Unique("LVL");
        // stock, minimum, maximum: one card for each side of every boundary of StockLevels.Of
        var cases = new (int Stock, int Min, int Max)[]
        {
            (0, 5, 0), (0, 0, 0), (0, 0, 10), (4, 5, 0), (5, 5, 0), (10, 5, 10), (11, 5, 10), (11, 0, 10), (7, 0, 0), (3, 5, 10),
        };
        for (var i = 0; i < cases.Length; i++)
        {
            var (stock, min, max) = cases[i];
            await CardAsync(admin, $"{prefix}-{i}", min, max, stock == 0 ? null : (warehouse, shelves[0], stock));
        }

        var all = await ItemsAsync(admin, $"/api/v1/materials?q={prefix}&pageSize=200");
        Assert.Equal(cases.Length, all.Count);

        foreach (var level in new[] { "empty", "low", "ok", "over" })
        {
            var expected = all.Where(m => m.GetProperty("level").GetString() == level).Select(Code).ToList();
            var filtered = (await ItemsAsync(admin, $"/api/v1/materials?q={prefix}&pageSize=200&level={level}")).Select(Code).ToList();
            var full = (await ItemsAsync(admin, $"/api/v1/materials?q={prefix}&pageSize=200&level={level}&view=full")).Select(Code).ToList();

            Assert.NotEmpty(expected);
            Assert.Equal(expected, filtered);
            Assert.Equal(expected, full);
        }
    }

    [Fact]
    public async Task A_supplier_counts_each_request_that_uses_it_once()
    {
        using var admin = await factory.AdminClientAsync();
        var listed = (await (await admin.GetAsync(U("/api/v1/suppliers?pageSize=200"))).JsonAsync()).GetProperty("items");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var used = 0;
        foreach (var supplier in listed.EnumerateArray())
        {
            var id = supplier.GetProperty("id").GetGuid();
            // the straightforward definition, one query per supplier
            var expected = await db.PurchaseRequests.CountAsync(
                p => p.SupplierId == id || p.Contacts.Any(c => c.SupplierId == id) || p.Quotes.Any(q => q.SupplierId == id));

            Assert.Equal(expected, supplier.GetProperty("requestCount").GetInt32());
            used += expected;
        }

        Assert.True(used > 0, "the demo data has suppliers in use");
    }

    [Fact]
    public async Task The_cached_supplier_counts_follow_the_next_purchase_change()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await ProcurementApi.SupplierAsync(admin);
        var flow = await ProcurementApi.PurchaseAsync(admin);
        Assert.Equal(0, await RequestCountAsync(admin, supplier));

        await flow.OkAsync(HttpMethod.Post, "/contacts", new { supplierId = supplier, contactedAt = ProcurementApi.Day(-1), channel = "phone" });

        Assert.Equal(1, await RequestCountAsync(admin, supplier));
    }

    private static async Task<int> RequestCountAsync(HttpClient client, Guid supplier) =>
        (await (await client.GetAsync(U($"/api/v1/suppliers?ids={supplier}"))).JsonAsync()).GetProperty("items").EnumerateArray()
            .Single(s => s.GetProperty("id").GetGuid() == supplier).GetProperty("requestCount").GetInt32();

    [Fact]
    public async Task Every_warehouse_summary_includes_its_whole_subtree()
    {
        using var admin = await factory.AdminClientAsync();
        // three levels, with stock and recent movements at each, and one card present in two of them
        var (root, rootShelves, _) = await WarehouseAsync(admin);
        var (child, childShelves, _) = await WarehouseAsync(admin, parentId: root);
        var (leaf, leafShelves, _) = await WarehouseAsync(admin, parentId: child);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (root, rootShelves[0], 5, 2), (leaf, leafShelves[0], 7, 3));
        await CardAsync(admin, Unique("TREE"), stock: (child, childShelves[0], 11));
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(admin, material, leaf, leafShelves[0], 4, 5)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await IssueAsync(admin, material, root, rootShelves[0], 2)).StatusCode);

        var dashboard = await (await admin.GetAsync(U("/api/v1/inventory/dashboard"))).JsonAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var warehouses = await db.Warehouses.AsNoTracking().ToListAsync();
        var cards = await db.Materials.AsNoTracking().Include(m => m.Locations).ToListAsync();
        var since = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-30);
        var moves = await db.StockMovements.AsNoTracking().Where(m => m.Date >= since).ToListAsync();
        var summaries = dashboard.GetProperty("warehouses").EnumerateArray().ToList();
        Assert.Equal(warehouses.Count, summaries.Count);

        foreach (var summary in summaries)
        {
            // the definition, written the straightforward way: the warehouse and everything below it
            var id = summary.GetProperty("id").GetGuid();
            var subtree = new HashSet<Guid> { id };
            while (warehouses.Where(w => w.ParentId is { } p && subtree.Contains(p) && !subtree.Contains(w.Id)).ToList() is { Count: > 0 } more)
            {
                subtree.UnionWith(more.Select(w => w.Id));
            }

            var held = cards.Select(m => (m.UnitCost, Quantity: m.Locations.Where(l => subtree.Contains(l.WarehouseId)).Sum(l => l.Quantity)))
                .Where(x => x.Quantity > 0).ToList();
            var recent = moves.Where(m => subtree.Contains(m.WarehouseId)).ToList();
            Assert.Equal(
                (held.Count, held.Sum(x => x.Quantity), Math.Round(held.Sum(x => x.Quantity * x.UnitCost), 2),
                    recent.Count(m => m.Quantity > 0), recent.Count(m => m.Quantity < 0),
                    recent.Where(m => m.Quantity > 0).Sum(m => m.Quantity), -recent.Where(m => m.Quantity < 0).Sum(m => m.Quantity)),
                (Number(summary, 0), Value(summary, 1), Value(summary, 2), Number(summary, 3), Number(summary, 4), Value(summary, 5), Value(summary, 6)));
        }

        // fields of a summary after id, code and name, in the order of WarehouseSummary
        static JsonElement Field(JsonElement summary, int index) => summary.EnumerateObject().Skip(3 + index).First().Value;
        static int Number(JsonElement summary, int index) => Field(summary, index).GetInt32();
        static decimal Value(JsonElement summary, int index) => Field(summary, index).GetDecimal();
    }

    [Fact]
    public async Task The_cached_dashboard_and_movement_total_follow_the_next_change()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin);

        var cards = await DashboardCardsAsync(admin);
        var movements = await MovementTotalAsync(admin);
        Assert.Equal(cards, await DashboardCardsAsync(admin));
        Assert.Equal(movements, await MovementTotalAsync(admin));

        await CardAsync(admin, Unique("CACHE"));
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(admin, material, warehouse, shelves[0], 5, 2)).StatusCode);

        Assert.Equal(cards + 1, await DashboardCardsAsync(admin));
        Assert.Equal(movements + 1, await MovementTotalAsync(admin));
    }

    [Fact]
    public async Task Concurrent_dashboard_requests_all_get_the_same_answer()
    {
        using var admin = await factory.AdminClientAsync();
        await CardAsync(admin, Unique("BURST")); // a new cache version, so the burst starts on a miss

        var responses = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => admin.GetAsync(U("/api/v1/inventory/dashboard"))));
        var bodies = await Task.WhenAll(responses.Select(r => r.Content.ReadAsStringAsync()));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Single(bodies.Distinct());
    }

    private static string Code(JsonElement material) => material.GetProperty("code").GetString()!;

    private static async Task<List<JsonElement>> ItemsAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await response.JsonAsync()).GetProperty("items").EnumerateArray()];
    }

    private static async Task<int> DashboardCardsAsync(HttpClient client) =>
        (await (await client.GetAsync(U("/api/v1/inventory/dashboard"))).JsonAsync()).GetProperty("totals").GetProperty("materials").GetInt32();

    private static async Task<int> MovementTotalAsync(HttpClient client) =>
        (await (await client.GetAsync(U("/api/v1/stock/movements?pageSize=1"))).JsonAsync()).GetProperty("total").GetInt32();

    private static async Task CardAsync(HttpClient client, string code, int min = 0, int max = 0, (Guid Warehouse, Guid Shelf, int Quantity)? stock = null)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/materials"), new
        {
            code,
            name = $"مادة {Guid.NewGuid():N}",
            kind = "raw",
            unit = "kg",
            minStock = min,
            maxStock = max,
            costMethod = "fifo",
            marginType = "percent",
            marginValue = 10,
            opening = stock is { } s ? new[] { new { warehouseId = s.Warehouse, shelfId = s.Shelf, quantity = s.Quantity, unitCost = 1 } } : [],
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
