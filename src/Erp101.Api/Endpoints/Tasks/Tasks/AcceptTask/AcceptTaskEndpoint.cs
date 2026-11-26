using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.AcceptTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.AcceptTask;

internal sealed class AcceptTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/accept", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new AcceptTaskCommand(id, version), ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Accept a task (If-Match)")
            .WithDescription("The assignee only (403 Task.NotAssignee). sent → accepted (422 Task.InvalidStatus otherwise).");
}
