using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The requisition board: searched, sorted and paged by the server.</summary>
[Collection(ApiCollection.Name)]
public sealed class RequisitionListTests(ApiFactory factory)
{
    [Fact]
    public async Task The_board_is_searched_sorted_and_paged_by_the_server()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 5, 1));
        var requester = Unique("REQ");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // Created with the later due date first, so neither the number nor the request date gives the due order.
        foreach (var days in new[] { 9, 2, 5 })
        {
            var created = await admin.PostAsJsonAsync(U("/api/v1/requisitions"), new
            {
                origin = "system",
                requester,
                requestDate = today,
                dueDate = today.AddDays(days),
                warehouseId = warehouse,
                notes = "",
                lines = new[] { new { materialId = material, quantity = 1m, note = "" } },
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var byDue = await ListAsync(admin, $"q={requester}&sort=due&pageSize=2&view=full");
        var second = await ListAsync(admin, $"q={requester}&sort=due&pageSize=2&page=2&view=full");
        var summary = await ListAsync(admin, $"q={requester}&sort=due");
        var nothing = await ListAsync(admin, $"q={requester}-missing");

        Assert.Equal(3, byDue.GetProperty("page").GetProperty("total").GetInt32());
        Assert.Equal([today.AddDays(2), today.AddDays(5)], DueDates(byDue));
        Assert.Equal([today.AddDays(9)], DueDates(second));
        Assert.Equal([today.AddDays(2), today.AddDays(5), today.AddDays(9)], DueDates(summary));
        Assert.Equal(0, nothing.GetProperty("page").GetProperty("total").GetInt32());
        // The tabs' counts follow neither the search nor the tab.
        Assert.True(nothing.GetProperty("counts").GetProperty("open").GetInt32() >= 3);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U("/api/v1/requisitions?sort=colour"))).StatusCode);
    }

    private static DateOnly[] DueDates(JsonElement list) =>
        [.. list.GetProperty("page").GetProperty("items").EnumerateArray().Select(r => DateOnly.Parse(r.GetProperty("dueDate").GetString()!, CultureInfo.InvariantCulture))];

    private static async Task<JsonElement> ListAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync(U($"/api/v1/requisitions?{query}"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }
}
