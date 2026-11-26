using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.MarkTaskSeen;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.MarkTaskSeen;

internal sealed class MarkTaskSeenEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/seen", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new MarkTaskSeenCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("The assignee opened the task")
            .WithDescription("Clears the \"new task\" notice. Idempotent, so no If-Match. Only the task's assignee (403 Task.NotAssignee).");
}
