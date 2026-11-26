using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasks;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetMyTasks;

internal sealed class GetMyTasksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/mine", async (ISender sender, CancellationToken ct) => (await sender.Send(new GetMyTasksQuery(), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("My tasks")
            .WithDescription("The caller's own tasks that are not archived, newest first, each with the caller's unread chat count.");
}
