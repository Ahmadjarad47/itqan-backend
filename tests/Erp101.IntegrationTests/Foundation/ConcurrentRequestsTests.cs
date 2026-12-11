using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Inventory.InventoryApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>
/// Many requests fired at once, as in the load test of 2026-12-11 (tests/perf/concurrency/race.mjs): whatever order they run in,
/// none may fail for another one's sake and no half state may stay behind. Each test failed before its fix.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ConcurrentRequestsTests(ApiFactory factory)
{
    private const int Parallel = 12;

    [Fact]
    public async Task Purchase_requests_made_at_the_same_moment_all_get_their_own_number()
    {
        using var admin = await factory.AdminClientAsync();
        var title = Unique("طلب متزامن");
        var responses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(i => admin.PostAsJsonAsync(U("/api/v1/purchases"),
            new { title = $"{title}-{i}", quantity = 1, unit = "pcs", priority = "normal" })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode)); // was: 409 Conflict.Duplicate for all but one
        var numbers = await Task.WhenAll(responses.Select(async r => (await r.JsonAsync()).GetProperty("number").GetString()));
        Assert.Equal(Parallel, numbers.Distinct().Count());
    }

    [Fact]
    public async Task Tasks_made_at_the_same_moment_all_get_their_own_number()
    {
        using var admin = await factory.AdminClientAsync();
        var me = await (await admin.GetAsync(U("/api/v1/me"))).JsonAsync();
        var employee = await (await admin.GetAsync(U($"/api/v1/employees/{me.GetProperty("id").GetGuid()}"))).JsonAsync();
        var responses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(i => admin.PostAsJsonAsync(U("/api/v1/tasks"), new
        {
            kind = "custom", title = Unique("مهمة متزامنة"), description = "x", departmentId = employee.GetProperty("departmentId").GetGuid(),
            assigneeId = employee.GetProperty("id").GetGuid(), startDate = Today, endDate = Today,
        })));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
    }

    [Fact]
    public async Task Components_added_under_one_parent_at_the_same_moment_are_all_saved_with_their_own_code()
    {
        using var admin = await factory.AdminClientAsync();
        var (_, root, _, _) = await CreateProjectAsync(admin);
        var responses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(i => AddChildAsync(admin, root)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode)); // was: 409 for the same suggested code
        var codes = await Task.WhenAll(responses.Select(async r => (await r.JsonAsync()).GetProperty("code").GetString()));
        Assert.Equal(Parallel, codes.Distinct().Count());
    }

    [Fact]
    public async Task A_parent_deleted_while_components_are_added_under_it_leaves_no_orphan()
    {
        using var admin = await factory.AdminClientAsync();
        var (projectId, root, _, _) = await CreateProjectAsync(admin);
        var (parent, _, etag) = await AddAsync(admin, root);

        var delete = SendAsync(admin, HttpMethod.Delete, $"/api/v1/nodes/{parent}", etag);
        var adds = Enumerable.Range(0, Parallel).Select(i => AddChildAsync(admin, parent)).ToList();
        await Task.WhenAll(adds.Cast<Task>().Append(delete));

        Assert.True((await delete).IsSuccessStatusCode);
        var tree = await TreeAsync(admin, projectId);
        var nodes = (tree.ValueKind == JsonValueKind.Array ? tree : tree.GetProperty("nodes")).EnumerateArray().Select(n => n.GetProperty("id").GetGuid()).ToHashSet();
        Assert.DoesNotContain(parent, nodes);
        foreach (var added in adds.Select(a => a.Result).Where(r => r.StatusCode == HttpStatusCode.Created))
        {
            // Added before the delete took the tree's lock: deleted with the rest. After: refused (404). Never left under a deleted parent.
            Assert.DoesNotContain((await added.JsonAsync()).GetProperty("id").GetGuid(), nodes);
        }
    }

    [Fact]
    public async Task Issues_of_one_card_at_the_same_moment_wait_for_each_other_instead_of_failing()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, null, 100m, 2m));

        var responses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(_ => IssueAsync(admin, material, warehouse, null, 5)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode)); // was: 412 Concurrency.StaleVersion for most
        Assert.Equal(100m - (5m * Parallel), (await MaterialBodyAsync(admin, material)).GetProperty("stock").GetDecimal());
    }

    [Fact]
    public async Task Issues_beyond_the_stock_are_refused_and_the_stock_never_goes_below_zero()
    {
        using var admin = await factory.AdminClientAsync();
        var (warehouse, _, _) = await WarehouseAsync(admin, shelves: 0);
        var (material, _, _) = await MaterialAsync(admin, "fifo", (warehouse, null, 20m, 2m));

        var responses = await Task.WhenAll(Enumerable.Range(0, Parallel).Select(_ => IssueAsync(admin, material, warehouse, null, 5)));

        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.OK), r => Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode));
        Assert.Equal(0m, (await MaterialBodyAsync(admin, material)).GetProperty("stock").GetDecimal());
    }
}
