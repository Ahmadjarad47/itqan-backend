using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Tasks.Commands.CompleteTask;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Tasks.CompleteTask;

internal sealed class CompleteTaskEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/complete", async (Guid id, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new CompleteTaskCommand(id, version), ct)).ToETagResult(http.Response, t => t.Version);
            })
            .RequireAuthorization(Permissions.TasksOwn)
            .WithTags(TasksTags.Tasks)
            .WithSummary("Complete a task (If-Match)")
            .WithDescription("The assignee only. active → completed, final. For an operation task the operation is completed in the same save: its consumables leave the stock "
                + "once, and if a card is short nothing is saved (422 Stock.Insufficient).");
}
