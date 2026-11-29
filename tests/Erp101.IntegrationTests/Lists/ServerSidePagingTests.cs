using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using Erp101.IntegrationTests.Procurement;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>Paging, searching, sorting and batch lookup done by the server, so the client never has to load a whole list.</summary>
[Collection(ApiCollection.Name)]
public sealed class ServerSidePagingTests(ApiFactory factory)
{
    [Fact]
    public async Task Suppliers_are_paged_searched_and_sorted_by_the_server()
    {
        using var admin = await factory.AdminClientAsync();
        var tag = Unique("PG");
        foreach (var (name, rating) in new[] { ("c", 2), ("a", 5), ("b", 1) })
        {
            await SupplierAsync(admin, $"{tag}-{name}", rating);
        }

        var first = await PageAsync(admin, $"/api/v1/suppliers?q={tag}&pageSize=2");
        var second = await PageAsync(admin, $"/api/v1/suppliers?q={tag}&pageSize=2&page=2");
        var byRating = await PageAsync(admin, $"/api/v1/suppliers?q={tag}&sort=-rating");

        Assert.Equal((3, true), (first.GetProperty("total").GetInt32(), first.GetProperty("hasNextPage").GetBoolean()));
        Assert.Equal([$"{tag}-a", $"{tag}-b"], Texts(first, "name"));
        Assert.Equal([$"{tag}-c"], Texts(second, "name"));
        Assert.False(second.GetProperty("hasNextPage").GetBoolean());
        Assert.Equal([$"{tag}-a", $"{tag}-c", $"{tag}-b"], Texts(byRating, "name"));
    }

    [Fact]
    public async Task A_page_is_never_larger_than_the_limit()
    {
        using var admin = await factory.AdminClientAsync();

        var page = await PageAsync(admin, "/api/v1/suppliers?pageSize=100000");

        Assert.Equal(200, page.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task Suppliers_can_be_read_by_ids_in_one_call()
    {
        using var admin = await factory.AdminClientAsync();
        var tag = Unique("ID");
        var wanted = new[] { await SupplierAsync(admin, $"{tag}-1", 3), await SupplierAsync(admin, $"{tag}-2", 3) };
        await SupplierAsync(admin, $"{tag}-3", 3);

        var page = await PageAsync(admin, $"/api/v1/suppliers?ids={wanted[0]}&ids={wanted[1]}");

        Assert.Equal([$"{tag}-1", $"{tag}-2"], Texts(page, "name"));
    }

    [Theory]
    [InlineData("/api/v1/suppliers?sort=password")]
    [InlineData("/api/v1/stock/movements?direction=sideways")]
    [InlineData("/api/v1/stock/movements?source=nowhere")]
    public async Task An_unknown_sort_or_filter_value_is_400(string url)
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.GetAsync(U(url));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_movement_log_is_searched_and_filtered_by_the_server()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, shelves, _) = await WarehouseAsync(admin);
        var (material, _, body) = await MaterialAsync(admin);
        var code = body.GetProperty("code").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await ReceiveAsync(admin, material, warehouse, shelves[0], 10, 2)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await IssueAsync(admin, material, warehouse, shelves[0], 4)).StatusCode);

        var byCardCode = await PageAsync(admin, $"/api/v1/stock/movements?q={code}");
        var incoming = await PageAsync(admin, $"/api/v1/stock/movements?q={code}&direction=in");
        var outgoing = await PageAsync(admin, $"/api/v1/stock/movements?q={code}&direction=out");
        var invoices = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&source=invoice");
        var byDocument = await PageAsync(admin, $"/api/v1/stock/movements?materialId={material}&q=INV-T");

        Assert.Equal(2, byCardCode.GetProperty("total").GetInt32());
        Assert.Equal(["receipt"], Texts(incoming, "type"));
        Assert.Equal(["issue"], Texts(outgoing, "type"));
        Assert.Equal(["receipt"], Texts(invoices, "type"));
        Assert.Equal(["receipt"], Texts(byDocument, "type"));
    }

    private static List<string> Texts(JsonElement page, string property) =>
        [.. page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty(property).GetString()!)];

    private static async Task<JsonElement> PageAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }

    private static async Task<Guid> SupplierAsync(HttpClient client, string name, int rating)
    {
        var response = await client.PostAsJsonAsync(U("/api/v1/suppliers"), new
        {
            name, category = "اختبار", rating, contactPerson = "", phone = "", email = "", city = "",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }
}
