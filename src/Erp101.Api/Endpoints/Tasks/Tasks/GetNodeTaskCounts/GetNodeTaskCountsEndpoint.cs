using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetNodeTaskCounts;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetNodeTaskCounts;

internal sealed class GetNodeTaskCountsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("projects/{id:guid}/task-counts", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetNodeTaskCountsQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Open tasks per component of a project")
            .WithDescription("Each count includes the components below. Without tasks.manage only the caller's own tasks are counted.");
}
