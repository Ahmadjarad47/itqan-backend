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

/// <summary>The project cards and the make pool a page at a time, with their costs and progress computed by the server.</summary>
[Collection(ApiCollection.Name)]
public sealed class ProjectCardAndPoolTests(ApiFactory factory)
{
    [Fact]
    public async Task Cards_are_paged_by_code_and_counted_per_program()
    {
        using var admin = await factory.AdminClientAsync();
        var before = await GetAsync(admin, "/api/v1/projects/cards?pageSize=1");
        await CreateProjectAsync(admin);
        await CreateProjectAsync(admin);

        var first = await GetAsync(admin, "/api/v1/projects/cards?pageSize=1");
        var second = await GetAsync(admin, "/api/v1/projects/cards?pageSize=1&page=2");
        var outside = await GetAsync(admin, "/api/v1/projects/cards?withoutProgram=true&pageSize=200");

        Assert.Equal(Count(before, "all") + 2, Count(first, "all"));
        Assert.Equal(Count(first, "all"), first.GetProperty("page").GetProperty("total").GetInt32());
        Assert.NotEqual(Cards(first).Single().GetProperty("id").GetGuid(), Cards(second).Single().GetProperty("id").GetGuid());
        Assert.Equal(Count(first, "withoutProgram"), outside.GetProperty("page").GetProperty("total").GetInt32());
        Assert.All(Cards(outside), c => Assert.Equal(JsonValueKind.Null, c.GetProperty("programId").ValueKind));
    }

    [Fact]
    public async Task A_card_carries_the_cost_and_progress_of_its_tree_and_the_cost_only_for_who_may_see_it()
    {
        using var admin = await factory.AdminClientAsync();
        var (project, root, _, _) = await CreateProjectAsync(admin);
        var (node, _, etag) = await AddAsync(admin, root, quantity: 3);
        Assert.Equal(HttpStatusCode.OK, (await DecideAsync(admin, node, etag, "buy")).StatusCode);
        await AssignPricedCardAsync(admin, node, 12);
        var (role, _) = await CreateRoleAsync(admin, Permissions.ProjectsView);
        using var viewer = await factory.SignedInClientAsync((await CreateEmployeeAsync(admin, role)).Email, "First12345");

        var card = await CardAsync(admin, project);
        var seen = await CardAsync(viewer, project);

        Assert.Equal(36m, card.GetProperty("unitCost").GetDecimal()); // 3 bought parts, each a warehouse card of 12
        Assert.Equal((2, 1), (card.GetProperty("levels").GetInt32(), card.GetProperty("mainComponents").GetInt32()));
        Assert.Equal(0m, card.GetProperty("progress").GetDecimal());
        Assert.Equal(root, card.GetProperty("rootNodeId").GetGuid());
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("unitCost").ValueKind);
    }

    [Fact]
    public async Task The_pool_is_paged_while_its_counts_and_totals_cover_every_make_component()
    {
        using var admin = await factory.AdminClientAsync();
        var (project, _, node) = await MakeComponentAsync(admin);
        await AddOpAsync(admin, node);

        var first = await GetAsync(admin, $"/api/v1/production/pool?projectId={project}&pageSize=1");
        var second = await GetAsync(admin, $"/api/v1/production/pool?projectId={project}&pageSize=1&page=2");
        var unplanned = await GetAsync(admin, $"/api/v1/production/pool?projectId={project}&state=unplanned");
        var running = await GetAsync(admin, $"/api/v1/production/pool?projectId={project}&state=running");

        Assert.Equal((2, 1), (first.GetProperty("total").GetInt32(), first.GetProperty("items").GetArrayLength()));
        Assert.NotEqual(Node(first), Node(second));
        Assert.Equal(2, first.GetProperty("counts").GetProperty("all").GetInt32());
        Assert.Equal((2, 1), (first.GetProperty("totals").GetProperty("components").GetInt32(), first.GetProperty("totals").GetProperty("operations").GetInt32()));
        Assert.Equal((1, 1), (unplanned.GetProperty("total").GetInt32(), running.GetProperty("total").GetInt32()));
        var planned = running.GetProperty("items")[0];
        Assert.Equal(node, planned.GetProperty("nodeId").GetGuid());
        Assert.Equal("mechanical", planned.GetProperty("discipline").GetString());
        Assert.True(planned.GetProperty("operationCost").GetDecimal() >= 0);
    }

    private static Guid Node(JsonElement pool) => pool.GetProperty("items")[0].GetProperty("nodeId").GetGuid();

    private static int Count(JsonElement cards, string name) => cards.GetProperty("counts").GetProperty(name).GetInt32();

    private static List<JsonElement> Cards(JsonElement response) => [.. response.GetProperty("page").GetProperty("items").EnumerateArray()];

    private static async Task<JsonElement> CardAsync(HttpClient client, Guid project)
    {
        for (var page = 1; ; page++)
        {
            var response = await GetAsync(client, $"/api/v1/projects/cards?withoutProgram=true&pageSize=200&page={page}");
            foreach (var card in Cards(response))
            {
                if (card.GetProperty("id").GetGuid() == project)
                {
                    return card;
                }
            }

            Assert.True(response.GetProperty("page").GetProperty("hasNextPage").GetBoolean(), "the new project is not listed");
        }
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }
}
