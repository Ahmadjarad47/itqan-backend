using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.LogTaskProgress;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.LogTaskProgress;

internal sealed class LogTaskProgressEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/progress", async (Guid id, LogTaskProgressRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new LogTaskProgressCommand(id, r.CompletedQuantity, r.QualityOk, r.Note, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Log a batch of work (If-Match)")
            .WithDescription("The assignee only, while the task is active (422 Task.NotActive). Progress = logged quantity over the target, up to 100. "
                + "An operation task raises its operation's progress to that percent, never lowers it. qualityOk=false is recorded on the task only.");
}
