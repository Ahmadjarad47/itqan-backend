using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The supply-request screen: one page from the server, with counts that cover every supply request.</summary>
[Collection(ApiCollection.Name)]
public sealed class SupplyRequestListTests(ApiFactory factory)
{
    [Fact]
    public async Task Pages_are_cut_by_the_server_and_the_counts_cover_every_supply_request()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var before = (await ListAsync(admin, "")).GetProperty("counts");
        for (var i = 0; i < 3; i++)
        {
            var created = await admin.PostAsJsonAsync(
                U("/api/v1/purchases"), new { title = "توريد", quantity = 2, unit = "kg", priority = i == 1 ? "urgent" : "normal", materialId = material, warehouseId = warehouse });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var first = await ListAsync(admin, $"materialId={material}&pageSize=2");
        var urgentFirst = await ListAsync(admin, $"warehouseId={warehouse}&sort=priority");

        Assert.Equal((3, 2), (first.GetProperty("total").GetInt32(), first.GetProperty("items").GetArrayLength()));
        var counts = first.GetProperty("counts");
        Assert.Equal(before.GetProperty("all").GetInt32() + 3, counts.GetProperty("all").GetInt32());
        Assert.Equal(before.GetProperty("pending").GetInt32() + 3, counts.GetProperty("pending").GetInt32());
        Assert.Equal(before.GetProperty("open").GetInt32() + 3, counts.GetProperty("open").GetInt32());
        Assert.Equal("urgent", urgentFirst.GetProperty("items")[0].GetProperty("priority").GetString());
        Assert.Equal(10, urgentFirst.GetProperty("items")[0].GetProperty("stagesDone").GetArrayLength());
        foreach (var segment in new[] { "awaiting", "late", "rejected", "received" })
        {
            Assert.Equal(0, (await ListAsync(admin, $"materialId={material}&segment={segment}")).GetProperty("total").GetInt32());
        }
    }

    [Fact]
    public async Task Suggestions_are_paged_and_leave_out_the_cards_already_requested_when_asked()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var prefix = Unique("SUG").ToUpperInvariant();
        var cards = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var created = await admin.PostAsJsonAsync(U("/api/v1/materials"), new
            {
                code = $"{prefix}-{i}",
                name = "بطاقة ناقصة",
                kind = "raw",
                unit = "kg",
                minStock = 10,
                maxStock = 50,
                costMethod = "fifo",
                opening = new[] { new { warehouseId = warehouse, shelfId = shelves[0], quantity = 3m, unitCost = 1m } },
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            cards.Add((await created.JsonAsync()).GetProperty("id").GetGuid());
        }

        var requested = await admin.PostAsJsonAsync(
            U("/api/v1/purchases"), new { title = "توريد", quantity = 47, unit = "kg", priority = "normal", materialId = cards[0], warehouseId = warehouse });
        Assert.Equal(HttpStatusCode.Created, requested.StatusCode);

        var page = await (await admin.GetAsync(U($"/api/v1/inventory/supply-suggestions?q={prefix}&hasOpenRequest=false&pageSize=1&page=2"))).JsonAsync();

        Assert.Equal(2, page.GetProperty("total").GetInt32());
        Assert.Equal(cards[2], page.GetProperty("items")[0].GetProperty("item").GetProperty("materialId").GetGuid());
    }

    private static async Task<JsonElement> ListAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync(U($"/api/v1/inventory/supply-requests?{query}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }
}
