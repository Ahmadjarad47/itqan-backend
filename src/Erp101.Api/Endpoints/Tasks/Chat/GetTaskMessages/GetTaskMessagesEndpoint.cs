using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Chat.Queries.GetTaskMessages;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Chat.GetTaskMessages;

internal sealed class GetTaskMessagesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("tasks/{id:guid}/messages", async (Guid id, ISender sender, CancellationToken ct, Guid? before = null) =>
                (await sender.Send(new GetTaskMessagesQuery(id, before), ct)).ToHttpResult())
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Chat)
            .WithSummary("The task's chat")
            .WithDescription("The newest 200, oldest first; before=<message id> gets the 200 before it. Open to the task's assignee and to anyone with tasks.manage (403 Task.NotAssignee otherwise).");
}
