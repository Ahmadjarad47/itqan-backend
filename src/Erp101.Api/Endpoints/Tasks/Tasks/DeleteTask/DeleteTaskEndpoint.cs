using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.DeleteTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.DeleteTask;

internal sealed class DeleteTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("tasks/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteTaskCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.TasksManage)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Delete a task (If-Match)")
            .WithDescription("Only while it is sent and its assignee has not seen it (409 Task.Started). Its progress, history and chat go with it.");
}
