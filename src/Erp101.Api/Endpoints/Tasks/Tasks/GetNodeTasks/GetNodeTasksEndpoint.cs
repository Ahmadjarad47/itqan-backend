using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTasks;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetNodeTasks;

internal sealed class GetNodeTasksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("nodes/{id:guid}/tasks", async (Guid id, ISender sender, CancellationToken ct, int page = 1, int pageSize = 20) =>
                (await sender.Send(new GetNodeTasksQuery(id, new PageRequest(page, pageSize)), ct)).ToHttpResult())
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Tasks of a component and those below it")
            .WithDescription("Not archived, newest first, paged. Without tasks.manage only the caller's own tasks.");
}
