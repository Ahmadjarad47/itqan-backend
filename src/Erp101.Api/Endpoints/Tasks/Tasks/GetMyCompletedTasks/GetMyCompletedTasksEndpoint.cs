using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetMyCompletedTasks;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetMyCompletedTasks;

internal sealed class GetMyCompletedTasksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/mine/completed", async (ISender sender, CancellationToken ct, int page = 1, int pageSize = 20) =>
                (await sender.Send(new GetMyCompletedTasksQuery(new PageRequest(page, pageSize)), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("My completed tasks")
            .WithDescription("The caller's completed tasks that are not archived, newest first, paged; each item is what GET tasks/{id} returns.");
}
