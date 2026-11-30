using System.Net;
using System.Text.Json;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using Erp101.IntegrationTests.Tasks;
using static Erp101.IntegrationTests.Bom.BomApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Lists;

/// <summary>What the task screens and the product tree read, so the client never has to hold every task.</summary>
[Collection(ApiCollection.Name)]
public sealed class TaskBoardTests(ApiFactory factory)
{
    [Fact]
    public async Task The_completed_tasks_of_an_employee_are_paged_apart_from_the_open_ones()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var colleague = await PersonAsync(factory, admin, Permissions.TasksOwn);
        for (var i = 0; i < 3; i++)
        {
            await CompletedAsync(admin, worker);
        }

        await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        await CompletedAsync(admin, colleague);

        var first = await GetAsync(worker.Client, "/api/v1/tasks/mine/completed?pageSize=2");
        var second = await GetAsync(worker.Client, "/api/v1/tasks/mine/completed?pageSize=2&page=2");
        var open = await GetAsync(worker.Client, "/api/v1/tasks/mine?view=full&open=true");
        var openRows = await GetAsync(worker.Client, "/api/v1/tasks/mine?open=true");

        Assert.Equal((3, 2, 1), (first.GetProperty("total").GetInt32(), Items(first).Count, Items(second).Count));
        Assert.All(Items(first).Concat(Items(second)), t => Assert.Equal("completed", t.GetProperty("status").GetString()));
        Assert.Equal(3, Items(first).Concat(Items(second)).Select(t => t.GetProperty("id").GetGuid()).Distinct().Count());
        Assert.True(Items(first)[0].GetProperty("version").GetUInt32() > 0);
        Assert.Equal(["sent"], open.EnumerateArray().Select(t => t.GetProperty("status").GetString()));
        Assert.Equal(1, openRows.GetArrayLength());
    }

    [Fact]
    public async Task The_department_report_adds_up_every_task_of_the_department_with_the_archived_ones()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var department = worker.DepartmentId;
        var before = await DepartmentAsync(admin, department);
        await CreateAsync(admin, CustomBody(worker.Id, department));
        var done = await CompletedAsync(admin, worker, department);
        await done.OkAsync(admin, HttpMethod.Put, "/archived", new { archived = true });

        var after = await DepartmentAsync(admin, department);

        Assert.Equal(2, after.Total - before.Total);
        Assert.Equal(1, after.Completed - before.Completed);
        // the new open task counts 0 % and the completed one 100 %
        var expected = ((before.Progress * before.Total) + 100) / after.Total;
        Assert.InRange(after.Progress, expected - 0.05m, expected + 0.05m);
        Assert.Equal(HttpStatusCode.Forbidden, (await worker.Client.GetAsync(U("/api/v1/tasks/report/departments"))).StatusCode);
    }

    [Fact]
    public async Task A_component_counts_and_lists_the_tasks_of_its_whole_subtree_and_an_employee_only_their_own()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        using var colleague = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var (project, root, _, _) = await CreateProjectAsync(admin);
        var (parent, _, _) = await AddAsync(admin, root);
        var (child, _, _) = await AddAsync(admin, parent);
        await CreateAsync(admin, ComponentBody(project, parent, worker));
        await CreateAsync(admin, ComponentBody(project, child, colleague));
        await FinishAsync(await CreateAsync(admin, ComponentBody(project, child, worker)), worker);

        var all = Counts(await GetAsync(admin, $"/api/v1/projects/{project}/task-counts"));
        var own = Counts(await GetAsync(worker.Client, $"/api/v1/projects/{project}/task-counts"));
        var listed = await GetAsync(admin, $"/api/v1/nodes/{parent}/tasks");
        var ownListed = await GetAsync(worker.Client, $"/api/v1/nodes/{parent}/tasks");

        Assert.Equal((2, 2, 1), (all[root], all[parent], all[child])); // the completed one is not open
        Assert.Equal((1, 1), (own[root], own[parent]));
        Assert.False(own.ContainsKey(child));
        Assert.Equal(3, listed.GetProperty("total").GetInt32());
        Assert.Equal(2, ownListed.GetProperty("total").GetInt32());
        Assert.All(Items(ownListed), t => Assert.Equal(worker.Id, t.GetProperty("assigneeId").GetGuid()));
    }

    [Theory]
    [InlineData("projects/{0}/task-counts")]
    [InlineData("nodes/{0}/tasks")]
    public async Task An_unknown_project_or_component_is_404(string route)
    {
        using var admin = await factory.AdminClientAsync();

        var response = await admin.GetAsync(U("/api/v1/" + string.Format(System.Globalization.CultureInfo.InvariantCulture, route, Guid.NewGuid())));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static object ComponentBody(Guid project, Guid node, Person assignee) => new
    {
        kind = "custom",
        projectId = project,
        nodeId = node,
        title = "مهمة مكون",
        departmentId = assignee.DepartmentId,
        assigneeId = assignee.Id,
        startDate = Erp101.IntegrationTests.Procurement.ProcurementApi.Day(0),
        endDate = Erp101.IntegrationTests.Procurement.ProcurementApi.Day(3),
    };

    private static async Task<TaskFlow> CompletedAsync(HttpClient admin, Person worker, Guid? department = null)
    {
        var flow = await CreateAsync(admin, CustomBody(worker.Id, department ?? worker.DepartmentId));
        await FinishAsync(flow, worker);
        return flow;
    }

    private static async Task FinishAsync(TaskFlow flow, Person worker)
    {
        foreach (var step in new[] { "/accept", "/start", "/complete" })
        {
            await flow.OkAsync(worker.Client, HttpMethod.Post, step);
        }
    }

    private static async Task<(int Total, int Completed, decimal Progress)> DepartmentAsync(HttpClient client, Guid department)
    {
        var report = await GetAsync(client, "/api/v1/tasks/report/departments");
        foreach (var row in report.EnumerateArray())
        {
            if (row.GetProperty("departmentId").GetGuid() == department)
            {
                return (row.GetProperty("total").GetInt32(), row.GetProperty("completed").GetInt32(), row.GetProperty("progress").GetDecimal());
            }
        }

        return (0, 0, 0);
    }

    private static Dictionary<Guid, int> Counts(JsonElement rows) =>
        rows.EnumerateArray().ToDictionary(r => r.GetProperty("nodeId").GetGuid(), r => r.GetProperty("open").GetInt32());

    private static List<JsonElement> Items(JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];

    private static async Task<JsonElement> GetAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(U(url));
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} → {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return await response.JsonAsync();
    }
}
