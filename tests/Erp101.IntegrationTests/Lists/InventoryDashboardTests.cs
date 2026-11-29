using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The warehouse dashboard carries every figure its screen shows, so the client holds neither the cards nor the requests.</summary>
[Collection(ApiCollection.Name)]
public sealed class InventoryDashboardTests(ApiFactory factory)
{
    private const int AlertsPerKind = 25;

    [Fact]
    public async Task The_server_counts_the_cards_that_have_stock()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var before = Total(await DashboardAsync(admin), "inStock");

        await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 3, 1));
        await MaterialAsync(admin);

        Assert.Equal(before + 1, Total(await DashboardAsync(admin), "inStock"));
    }

    [Fact]
    public async Task A_supply_request_that_passed_quality_control_is_counted_as_awaiting_receipt_at_once()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 1, 1));
        var (supplier, _, _) = await Procurement.ProcurementApi.SupplierAsync(admin);
        var flow = await PurchaseAsync(admin, materialId: material, warehouseId: warehouse, unit: "kg");
        var before = Total(await DashboardAsync(admin), "awaitingReceipt");

        await WalkAsync(flow, supplier, warehouse, "quality-control");

        // Only the purchase changed, which does not touch the cached inventory figures: this one must not wait for them.
        Assert.Equal(before + 1, Total(await DashboardAsync(admin), "awaitingReceipt"));
    }

    [Fact]
    public async Task Only_the_first_alerts_of_each_kind_are_sent_and_the_counts_cover_them_all()
    {
        using var admin = await factory.AdminClientAsync();
        var before = (await DashboardAsync(admin)).GetProperty("alertCounts").GetProperty("danger").GetInt32();
        for (var i = 0; i <= AlertsPerKind; i++)
        {
            var created = await admin.PostAsJsonAsync(U("/api/v1/materials"), new
            {
                code = Unique("ALR"), name = $"مادة نافدة {Guid.NewGuid():N}", kind = "raw", unit = "kg", minStock = 5, maxStock = 0, costMethod = "fifo",
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var dashboard = await DashboardAsync(admin);

        var alerts = dashboard.GetProperty("alerts").EnumerateArray().ToList();
        Assert.Equal(AlertsPerKind, alerts.Count(a => a.GetProperty("kind").GetString() == "stock-empty"));
        Assert.All(alerts.GroupBy(a => a.GetProperty("kind").GetString()), kind => Assert.True(kind.Count() <= AlertsPerKind));
        var counts = dashboard.GetProperty("alertCounts");
        Assert.Equal(before + AlertsPerKind + 1, counts.GetProperty("danger").GetInt32());
        foreach (var tone in new[] { "danger", "warning", "info" })
        {
            Assert.True(counts.GetProperty(tone).GetInt32() >= alerts.Count(a => a.GetProperty("tone").GetString() == tone));
        }
    }

    private static async Task<JsonElement> DashboardAsync(HttpClient client)
    {
        var response = await client.GetAsync(U("/api/v1/inventory/dashboard"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    private static int Total(JsonElement dashboard, string name) => dashboard.GetProperty("totals").GetProperty(name).GetInt32();
}
