using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.ReturnTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.ReturnTask;

internal sealed class ReturnTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/return", async (Guid id, ReturnTaskRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new ReturnTaskCommand(id, r.Reason, r.Note, version), ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Return a task to the manager (If-Match)")
            .WithDescription("The assignee only, while the task is sent. reason: time | department | other (note required for other, 400). The manager sends it again with POST /tasks/{id}/resend.");
}
