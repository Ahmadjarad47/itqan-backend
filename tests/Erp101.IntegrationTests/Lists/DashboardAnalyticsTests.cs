using System.Net;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Production.ProductionApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>Part 14: the analytics dashboard, computed by the server, cached per section and cut by permission.</summary>
[Collection(ApiCollection.Name)]
public sealed class DashboardAnalyticsTests(ApiFactory factory)
{
    private const string Url = "/api/v1/dashboard/analytics";

    [Theory]
    [InlineData(7, 1, 7)]
    [InlineData(30, 1, 30)]
    [InlineData(90, 7, 13)]
    public async Task Each_range_has_its_buckets(int range, int bucketDays, int points)
    {
        using var admin = await factory.AdminClientAsync();

        var analytics = await GetAsync(admin, $"{Url}?range={range}");

        Assert.Equal(range, analytics.GetProperty("range").GetInt32());
        Assert.Equal(bucketDays, analytics.GetProperty("bucketDays").GetInt32());
        Assert.Equal(points, Trend(analytics, "tasks", "created").GetProperty("series").GetArrayLength());
        Assert.Equal(points, Trend(analytics, "purchases", "received").GetProperty("series").GetArrayLength());
        Assert.Equal(points, Trend(analytics, "operations", "completed").GetProperty("series").GetArrayLength());
    }

    [Fact]
    public async Task The_figures_follow_what_is_stored_and_the_cache_resets_on_a_write()
    {
        using var admin = await factory.AdminClientAsync();
        using var person = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var before = await GetAsync(admin, Url);

        var (_, _, node) = await MakeComponentAsync(admin);
        await AddOpAsync(admin, node);
        await CreateAsync(admin, CustomBody(person.Id, person.DepartmentId));
        var after = await GetAsync(admin, Url);

        Assert.Equal(Int(before, "projects", "total") + 1, Int(after, "projects", "total"));
        Assert.True(Int(after, "components", "make") > Int(before, "components", "make"));
        Assert.Equal(Total(before, "tasks", "created") + 1, Total(after, "tasks", "created"));
        var today = Trend(after, "tasks", "created").GetProperty("series").EnumerateArray().Last().GetDecimal();
        Assert.True(today >= 1, "a task created today is counted in the last bucket");
        Assert.Equal(
            Sum(after.GetProperty("operations").GetProperty("byLocation")),
            Sum(before.GetProperty("operations").GetProperty("byLocation")) + 1);
    }

    [Fact]
    public async Task Purchases_match_the_purchase_list()
    {
        using var admin = await factory.AdminClientAsync();

        var analytics = await GetAsync(admin, Url);
        var cards = await GetAsync(admin, "/api/v1/purchases/summary");

        var purchases = analytics.GetProperty("purchases");
        Assert.Equal(11, purchases.GetProperty("stages").GetArrayLength());
        Assert.Equal(cards.GetProperty("all").GetInt32(), Sum(purchases.GetProperty("stages")));
        Assert.Equal(cards.GetProperty("open").GetInt32(), purchases.GetProperty("open").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, purchases.GetProperty("spend").ValueKind);
    }

    [Fact]
    public async Task Lists_are_capped()
    {
        using var admin = await factory.AdminClientAsync();

        var analytics = await GetAsync(admin, Url);

        Assert.True(analytics.GetProperty("purchases").GetProperty("mostLate").GetArrayLength() <= 10);
        Assert.True(analytics.GetProperty("operations").GetProperty("mostLate").GetArrayLength() <= 10);
        Assert.True(analytics.GetProperty("operations").GetProperty("upcoming").GetArrayLength() <= 7);
        Assert.True(analytics.GetProperty("tasks").GetProperty("mostOverdue").GetArrayLength() <= 10);
    }

    [Fact]
    public async Task A_section_the_caller_may_not_see_is_null_and_spend_needs_costing_view()
    {
        using var admin = await factory.AdminClientAsync();
        var (role, _) = await CreateRoleAsync(admin, Permissions.DashboardView, Permissions.ProcurementView);
        using var buyer = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, role)).Email, "First12345");

        var seen = await GetAsync(buyer, Url);

        foreach (var section in new[] { "projects", "components", "operations", "tasks", "stock" })
        {
            Assert.Equal(JsonValueKind.Null, seen.GetProperty(section).ValueKind);
        }

        Assert.Equal(JsonValueKind.Null, seen.GetProperty("purchases").GetProperty("spend").ValueKind);
        var keys = seen.GetProperty("kpis").EnumerateArray().Select(k => k.GetProperty("key").GetString()).ToList();
        Assert.All(keys, key => Assert.StartsWith("purchases.", key));
        Assert.DoesNotContain("purchases.spend", keys);
    }

    [Fact]
    public async Task The_range_is_checked_and_the_permission_required()
    {
        using var admin = await factory.AdminClientAsync();
        using var anonymous = factory.CreateClient();
        var (role, _) = await CreateRoleAsync(admin, Permissions.ProjectsView);
        using var outsider = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, role)).Email, "First12345");

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync(U($"{Url}?range=15"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(U(Url))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync(U(Url))).StatusCode);
    }

    [Fact]
    public async Task A_warm_read_barely_touches_the_database()
    {
        using var admin = await factory.AdminClientAsync();
        await GetAsync(admin, $"{Url}?range=7");

        var warm = await factory.Queries.MeasureAsync(() => GetAsync(admin, $"{Url}?range=7"));

        // Only the purchases awaiting receipt, which the inventory dashboard counts outside its cache.
        Assert.True(warm <= 2, $"a cached read sent {warm} statements");
    }

    private static JsonElement Trend(JsonElement analytics, string section, string name) =>
        analytics.GetProperty(section).GetProperty(name);

    private static decimal Total(JsonElement analytics, string section, string name) =>
        Trend(analytics, section, name).GetProperty("total").GetDecimal();

    private static int Int(JsonElement analytics, string section, string name) =>
        analytics.GetProperty(section).GetProperty(name).GetInt32();

    private static int Sum(JsonElement array) => array.EnumerateArray().Sum(e => e.GetInt32());

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }
}
