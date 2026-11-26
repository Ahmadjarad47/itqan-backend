using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Chat.Commands.PostTaskMessage;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Chat.PostTaskMessage;

internal sealed class PostTaskMessageEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/messages", async (Guid id, PostTaskMessageRequest r, ISender sender, CancellationToken ct) =>
                (await sender.Send(new PostTaskMessageCommand(id, r.Text ?? string.Empty), ct)).ToCreatedResult(m => $"/api/v1/tasks/{m.TaskId}/messages"))
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Chat)
            .WithSummary("Post a chat message")
            .WithDescription("Text 1 to 2000 characters. No If-Match: chat is outside the task's version, so posting never changes the task's ETag. "
                + "The author's own read marker moves to the message.");
}
