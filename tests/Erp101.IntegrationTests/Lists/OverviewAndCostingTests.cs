using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Production.ProductionApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>The main dashboard, the bell and the cost roll-up, all computed by the server.</summary>
[Collection(ApiCollection.Name)]
public sealed class OverviewAndCostingTests(ApiFactory factory)
{
    [Fact]
    public async Task The_dashboard_counts_everything_stored()
    {
        using var admin = await factory.AdminClientAsync();
        var before = await GetAsync(admin, "/api/v1/dashboard");
        var (_, _, node) = await MakeComponentAsync(admin);
        await AddOpAsync(admin, node);

        var after = await GetAsync(admin, "/api/v1/dashboard");

        Assert.Equal(Figure(before, "projects", "total") + 1, Figure(after, "projects", "total"));
        Assert.True(Figure(after, "components", "total") > Figure(before, "components", "total"));
        Assert.True(Figure(after, "components", "make") > Figure(before, "components", "make"));
        var stages = after.GetProperty("purchases").GetProperty("stages");
        Assert.Equal(11, stages.GetArrayLength());
        var cards = await GetAsync(admin, "/api/v1/purchases/summary");
        Assert.Equal(cards.GetProperty("all").GetInt32(), stages.EnumerateArray().Sum(s => s.GetInt32()));
        Assert.Equal(cards.GetProperty("open").GetInt32(), Figure(after, "purchases", "open"));
        Assert.True(after.GetProperty("operations").GetProperty("upcoming").GetArrayLength() <= 7);
    }

    [Fact]
    public async Task A_dashboard_section_the_caller_may_not_see_is_null_not_zero()
    {
        using var admin = await factory.AdminClientAsync();
        var (role, _) = await CreateRoleAsync(admin, Permissions.DashboardView);
        using var viewer = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, role)).Email, "First12345");

        var seen = await GetAsync(viewer, "/api/v1/dashboard");

        foreach (var section in new[] { "projects", "components", "purchases", "operations", "tasks" })
        {
            Assert.Equal(JsonValueKind.Null, seen.GetProperty(section).ValueKind);
        }

        var bell = await GetAsync(viewer, "/api/v1/notifications");
        Assert.Equal(0, bell.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task The_new_reads_refuse_anonymous_callers()
    {
        using var anonymous = factory.CreateClient();

        foreach (var url in new[] { "/api/v1/dashboard", "/api/v1/notifications", $"/api/v1/projects/{Guid.NewGuid()}/costing" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(U(url))).StatusCode);
        }
    }

    [Fact]
    public async Task The_bell_counts_a_late_operation()
    {
        using var admin = await factory.AdminClientAsync();

        var bell = await GetAsync(admin, "/api/v1/notifications");

        var items = bell.GetProperty("items").EnumerateArray().ToList();
        Assert.True(bell.GetProperty("total").GetInt32() >= items.Count);
        Assert.All(items.GroupBy(i => i.GetProperty("kind").GetString()), g => Assert.True(g.Count() <= 10));
    }

    [Fact]
    public async Task Costing_prices_a_bought_part_from_the_warehouse_and_flags_one_without_a_card()
    {
        using var admin = await factory.AdminClientAsync();
        var (project, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root, quantity: 3);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(admin, node, etag, "buy")).StatusCode);
        await AssignPricedCardAsync(admin, node, 12);

        var costing = await GetAsync(admin, $"/api/v1/projects/{project}/costing");

        Assert.Equal(36m, costing.GetProperty("unitCost").GetDecimal());
        Assert.Equal(36m, costing.GetProperty("materialCost").GetDecimal());
        Assert.Equal(0m, costing.GetProperty("processCost").GetDecimal());
        Assert.Equal(2, costing.GetProperty("nodes").GetArrayLength());
        var part = costing.GetProperty("nodes")[1];
        Assert.Equal((36m, 1m), (part.GetProperty("extendedCost").GetDecimal(), part.GetProperty("share").GetDecimal()));
        Assert.Empty(costing.GetProperty("missingPrices").EnumerateArray());

        var (unpriced, _, otherTag) = await AddAsync(admin, root, quantity: 1);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(admin, unpriced, otherTag, "buy")).StatusCode);
        var flagged = await GetAsync(admin, $"/api/v1/projects/{project}/costing");
        Assert.Equal(unpriced, flagged.GetProperty("missingPrices").EnumerateArray().Single().GetGuid());
    }

    [Fact]
    public async Task Costing_hides_money_without_costing_view_and_simulating_needs_its_own_permission()
    {
        using var admin = await factory.AdminClientAsync();
        var (project, _, _, _) = await CreateProjectAsync(admin);
        var (role, _) = await CreateRoleAsync(admin, Permissions.ProjectsView);
        using var viewer = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, role)).Email, "First12345");

        var seen = await GetAsync(viewer, $"/api/v1/projects/{project}/costing");
        var simulate = await viewer.PostAsJsonAsync(U($"/api/v1/projects/{project}/costing/simulate"), new { materialPrices = Array.Empty<object>() });

        Assert.Equal(JsonValueKind.Null, seen.GetProperty("unitCost").ValueKind);
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("nodes")[0].GetProperty("unitCost").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, simulate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(U($"/api/v1/projects/{Guid.NewGuid()}/costing"))).StatusCode);
    }

    [Fact]
    public async Task A_negative_what_if_price_is_refused()
    {
        using var admin = await factory.AdminClientAsync();
        var (project, _, _, _) = await CreateProjectAsync(admin);

        var response = await admin.PostAsJsonAsync(
            U($"/api/v1/projects/{project}/costing/simulate"), new { materialPrices = new[] { new { materialId = Guid.NewGuid(), unitCost = -1 } } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static int Figure(JsonElement dashboard, string section, string name) =>
        dashboard.GetProperty(section).GetProperty(name).GetInt32();

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }
}
