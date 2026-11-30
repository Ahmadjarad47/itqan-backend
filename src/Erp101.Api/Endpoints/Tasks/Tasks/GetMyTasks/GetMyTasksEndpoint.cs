using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasks;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasksFull;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetMyTasks;

internal sealed class GetMyTasksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/mine", async (ISender sender, CancellationToken ct, string? view = null, bool open = false) =>
            {
                var full = ListView.IsFull(view, out var problem);
                if (problem is not null)
                {
                    return problem;
                }

                return full
                    ? (await sender.Send(new GetMyTasksFullQuery(open), ct)).ToHttpResult()
                    : (await sender.Send(new GetMyTasksQuery(open), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("My tasks")
            .WithDescription("The caller's own tasks that are not archived, newest first, each with the caller's unread chat count. "
                + "open=true leaves out the completed tasks (read them from tasks/mine/completed). "
                + "view=full: each item is what GET tasks/{id} returns (progress entries, history, version) instead of the list row.");
}
