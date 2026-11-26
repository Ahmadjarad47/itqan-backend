using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.StartTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.StartTask;

internal sealed class StartTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/start", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new StartTaskCommand(id, version), ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Start a task (If-Match)")
            .WithDescription("The assignee only. accepted → active (422 Task.InvalidStatus otherwise).");
}
