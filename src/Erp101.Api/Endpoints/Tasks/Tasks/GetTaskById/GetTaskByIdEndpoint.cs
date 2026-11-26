using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetTaskById;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.GetTaskById;

internal sealed class GetTaskByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/{id:guid}", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new GetTaskByIdQuery(id), ct)).ToETagResult(response, t => t.Version))
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("One task (returns an ETag)")
            .WithDescription("With its progress entries, status history and the computed values (title, context, completed quantity, progress, overdue, unread). "
                + "Open to the task's assignee and to anyone with tasks.manage (403 Task.NotAssignee otherwise).");
}
