using System.Net;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>A card's history a page at a time, and the lookups its screens need without holding every card.</summary>
[Collection(ApiCollection.Name)]
public sealed class MaterialHistoryTests(ApiFactory factory)
{
    [Fact]
    public async Task Pages_run_newest_first_and_carry_the_balances_of_the_whole_ledger()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 10, 2));
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(admin, material, warehouse, shelves[0], 5, 4)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await IssueAsync(admin, material, warehouse, shelves[0], 12)).StatusCode);

        var ledger = (await GetAsync(admin, $"/api/v1/materials/{material}/ledger")).GetProperty("rows").EnumerateArray().Reverse().ToList();
        var first = await GetAsync(admin, $"/api/v1/materials/{material}/history?pageSize=2");
        var second = await GetAsync(admin, $"/api/v1/materials/{material}/history?pageSize=2&page=2");

        Assert.Equal(3, first.GetProperty("total").GetInt32());
        var paged = Items(first).Concat(Items(second)).ToList();
        Assert.Equal(ledger.Select(r => r.GetRawText()), paged.Select(r => r.GetRawText()));
    }

    [Fact]
    public async Task The_history_is_filtered_by_operation_and_by_incoming_quantities()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, shelves[0], 10, 2));
        Assert.Equal(HttpStatusCode.OK, (await IssueAsync(admin, material, warehouse, shelves[0], 4)).StatusCode);

        var issues = await GetAsync(admin, $"/api/v1/materials/{material}/history?type=issue");
        var incoming = await GetAsync(admin, $"/api/v1/materials/{material}/history?incoming=true");

        Assert.Equal([-4m], Items(issues).Select(r => r.GetProperty("quantity").GetDecimal()));
        Assert.Equal([10m], Items(incoming).Select(r => r.GetProperty("quantity").GetDecimal()));
    }

    [Theory]
    [InlineData("?type=gift", HttpStatusCode.BadRequest)]
    [InlineData("", HttpStatusCode.NotFound)]
    public async Task A_bad_operation_or_an_unknown_card_is_refused(string query, HttpStatusCode expected)
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.GetAsync(U($"/api/v1/materials/{Guid.NewGuid()}/history{query}"));

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task One_card_can_be_looked_up_by_its_exact_code_whatever_its_case()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, _, body) = await MaterialAsync(admin);
        var code = body.GetProperty("code").GetString()!;

        var exact = await GetAsync(admin, $"/api/v1/materials?code={code.ToLowerInvariant()}");
        var partOfIt = await GetAsync(admin, $"/api/v1/materials?code={code[..^1]}");

        Assert.Equal([code], Items(exact).Select(r => r.GetProperty("code").GetString()));
        Assert.Equal(0, partOfIt.GetProperty("total").GetInt32());
    }

    private static List<JsonElement> Items(JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }
}
