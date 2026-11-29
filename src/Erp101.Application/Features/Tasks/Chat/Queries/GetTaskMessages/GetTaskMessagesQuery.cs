using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Chat.Common;

namespace Erp101.Application.Features.Tasks.Chat.Queries.GetTaskMessages;

/// <summary>The newest messages of the task's chat (or those before the message <paramref name="Before"/>), oldest first.</summary>
public sealed record GetTaskMessagesQuery(Guid TaskId, Guid? Before = null) : IQuery<IReadOnlyList<TaskMessageResponse>>;
