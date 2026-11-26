using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Chat.Common;

namespace Erp101.Application.Features.Tasks.Chat.Queries.GetTaskMessages;

/// <summary>The task's chat, oldest first.</summary>
public sealed record GetTaskMessagesQuery(Guid TaskId) : IQuery<IReadOnlyList<TaskMessageResponse>>;
