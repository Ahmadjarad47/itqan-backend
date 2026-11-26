using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Chat.Queries.GetTaskMessages;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Chat.GetTaskMessages;

internal sealed class GetTaskMessagesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/{id:guid}/messages", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetTaskMessagesQuery(id), ct)).ToHttpResult())
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Chat)
            .WithSummary("The task's chat")
            .WithDescription("Oldest first. Open to the task's assignee and to anyone with tasks.manage (403 Task.NotAssignee otherwise).");
}
