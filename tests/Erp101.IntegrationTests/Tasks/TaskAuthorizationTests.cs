using System.Net;
using Erp101.Domain.People;
using Erp101.IntegrationTests.Infrastructure;
using static Erp101.IntegrationTests.Files.FilesApi;
using static Erp101.IntegrationTests.Organization.OrganizationApi;
using static Erp101.IntegrationTests.Tasks.TasksApi;

namespace Erp101.IntegrationTests.Tasks;

/// <summary>Security: archived tasks take no more work, and a task's files need the same permission as the task.</summary>
[Collection(ApiCollection.Name)]
public sealed class TaskAuthorizationTests(ApiFactory factory)
{
    [Fact]
    public async Task The_assignee_cannot_work_on_an_archived_task()
    {
        using var admin = await factory.AdminClientAsync();
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var task = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));
        await task.OkAsync(admin, HttpMethod.Put, "/archived", new { archived = true });

        var accept = await task.AcceptAsync(worker.Client);

        Assert.Equal("Task.Archived", await accept.ProblemCodeAsync());
    }

    [Fact]
    public async Task Task_files_need_tasks_own_even_for_the_assignee()
    {
        using var admin = await factory.AdminClientAsync();
        using var withoutPermission = await PersonAsync(factory, admin, Permissions.DashboardView);
        using var worker = await PersonAsync(factory, admin, Permissions.TasksOwn);
        var refusedTask = await CreateAsync(admin, CustomBody(withoutPermission.Id, withoutPermission.DepartmentId));
        var allowedTask = await CreateAsync(admin, CustomBody(worker.Id, worker.DepartmentId));

        var refused = await UploadAsync(withoutPermission.Client, "task", refusedTask.Id, "a.pdf");
        var allowed = await UploadAsync(worker.Client, "task", allowedTask.Id, "a.pdf");

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
    }
}
