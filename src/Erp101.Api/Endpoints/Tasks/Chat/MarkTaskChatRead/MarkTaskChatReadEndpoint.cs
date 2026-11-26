using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Tasks.Chat.Commands.MarkTaskChatRead;
using Mediator;

namespace Erp101.Api.Endpoints.Tasks.Chat.MarkTaskChatRead;

internal sealed class MarkTaskChatReadEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("tasks/{id:guid}/messages/read", async (Guid id, ISender sender, CancellationToken ct) =>
                (await sender.Send(new MarkTaskChatReadCommand(id), ct)).ToHttpResult())
            .RequireAuthorization(TasksTags.OwnOrManage)
            .WithTags(TasksTags.Chat)
            .WithSummary("Mark the chat read")
            .WithDescription("The caller has read everything so far; their unread count for this task goes to zero. Idempotent, no If-Match.");
}
