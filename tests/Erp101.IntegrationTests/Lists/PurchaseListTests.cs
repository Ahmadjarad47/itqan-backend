using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Procurement.ProcurementApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The purchase list and the supplier list a page at a time, with the figures their screens show.</summary>
[Collection(ApiCollection.Name)]
public sealed class PurchaseListTests(ApiFactory factory)
{
    [Fact]
    public async Task Warehouse_staff_read_suppliers_but_do_not_change_them()
    {
        using var admin = await factory.AdminClientAsync();
        var (role, _) = await CreateRoleAsync(admin, Permissions.InventoryView);
        using var keeper = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, role)).Email, "First12345");
        var (supplier, etag, _) = await SupplierAsync(admin);

        var list = await keeper.GetAsync(U($"/api/v1/suppliers?ids={supplier}"));
        var one = await keeper.GetAsync(U($"/api/v1/suppliers/{supplier}"));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (list.StatusCode, one.StatusCode));
        var row = Items(await list.JsonAsync()).Single();
        Assert.Equal("sales@supplier.example", row.GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await keeper.PostAsJsonAsync(U("/api/v1/suppliers"), new { name = Unique("مورد"), rating = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(keeper, HttpMethod.Delete, $"/api/v1/suppliers/{supplier}", etag)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await keeper.GetAsync(U("/api/v1/purchases"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await keeper.GetAsync(U("/api/v1/purchases/summary"))).StatusCode);
    }

    [Fact]
    public async Task Suppliers_are_filtered_by_category_and_each_row_carries_its_version_and_awards()
    {
        using var admin = await factory.AdminClientAsync();
        var tag = Unique("CAT");
        var created = await admin.PostAsJsonAsync(U("/api/v1/suppliers"), new { name = tag, category = tag, rating = 3 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var supplier = (await created.JsonAsync()).GetProperty("id").GetGuid();
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        await WalkAsync(await PurchaseAsync(admin), supplier, warehouse, "mcdm-decision");
        await (await PurchaseAsync(admin)).OkAsync(HttpMethod.Post, "/contacts", new { supplierId = supplier, contactedAt = Day(-1), channel = "phone" });

        var row = Items(await GetAsync(admin, $"/api/v1/suppliers?category={tag}")).Single();

        Assert.Equal((1, 2), (row.GetProperty("awardedCount").GetInt32(), row.GetProperty("requestCount").GetInt32()));
        var update = await SendAsync(
            admin, HttpMethod.Put, $"/api/v1/suppliers/{supplier}", new System.Net.Http.Headers.EntityTagHeaderValue($"\"{row.GetProperty("version").GetUInt32()}\""),
            new { name = tag, category = tag, rating = 4, contactPerson = "", phone = "", email = "", city = "" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
    }

    [Fact]
    public async Task The_list_finds_a_supplier_that_only_quoted_and_the_requests_without_a_project()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var quoted = await PurchaseAsync(admin);
        await WalkAsync(quoted, supplier, warehouse, "options-presented");

        var chosen = await GetAsync(admin, $"/api/v1/purchases?supplierId={supplier}");
        var involved = await GetAsync(admin, $"/api/v1/purchases?involving={supplier}&withoutProject=true");

        Assert.Equal(0, chosen.GetProperty("total").GetInt32());
        var row = Items(involved).Single();
        Assert.Equal(quoted.Id, row.GetProperty("id").GetGuid());
        Assert.Equal([true, true, true, true, false, false, false, false, false, false], row.GetProperty("stagesDone").EnumerateArray().Select(s => s.GetBoolean()));
        Assert.Equal(2, row.GetProperty("researchDays").GetInt32());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("qualityResult").ValueKind);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("nodeCode").ValueKind);
    }

    [Fact]
    public async Task The_summary_counts_every_request_by_the_same_rules_as_the_list()
    {
        using var admin = await factory.AdminClientAsync();
        var (supplier, _, _) = await SupplierAsync(admin);
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var before = await GetAsync(admin, "/api/v1/purchases/summary");

        await WalkAsync(await PurchaseAsync(admin, quantity: 10), supplier, warehouse, "mcdm-decision", price: 8);

        var after = await GetAsync(admin, "/api/v1/purchases/summary");
        Assert.Equal(1, Count(after, "all") - Count(before, "all"));
        Assert.Equal(1, Count(after, "open") - Count(before, "open"));
        Assert.Equal(1, Count(after, "withoutProject") - Count(before, "withoutProject"));
        Assert.Equal(80m, after.GetProperty("committedValue").GetDecimal() - before.GetProperty("committedValue").GetDecimal());
        foreach (var (figure, filter) in new[]
        {
            ("all", ""), ("awaitingQuotes", "state=awaiting-quotes"), ("incoming", "state=incoming"), ("late", "state=late"),
            ("completed", "state=completed"), ("open", "state=open"), ("withoutProject", "withoutProject=true"),
        })
        {
            Assert.Equal(Count(after, figure), (await GetAsync(admin, $"/api/v1/purchases?pageSize=1&{filter}")).GetProperty("total").GetInt32());
        }
    }

    private static int Count(JsonElement summary, string name) => summary.GetProperty(name).GetInt32();

    private static List<JsonElement> Items(JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.JsonAsync();
    }
}
