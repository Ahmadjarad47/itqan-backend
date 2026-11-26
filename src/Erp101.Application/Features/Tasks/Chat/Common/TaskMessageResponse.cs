namespace Erp101.Application.Features.Tasks.Chat.Common;

public sealed record TaskMessageResponse(Guid Id, Guid TaskId, Guid AuthorId, string AuthorName, DateTimeOffset At, string Text);
