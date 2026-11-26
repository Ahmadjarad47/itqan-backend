using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.ResendTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.ResendTask;

internal sealed class ResendTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/resend", async (Guid id, ResendTaskRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new ResendTaskCommand(id, r.DepartmentId, r.AssigneeId, r.Note, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Send a returned task again (If-Match)")
            .WithDescription("Only a returned (rejected) task (422 Task.InvalidStatus). Same or another person of a department; the reason is cleared and the task is sent, unseen.");
}
