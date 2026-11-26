using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Chat.Common;

namespace Erp101.Application.Features.Tasks.Chat.Commands.PostTaskMessage;

/// <summary>T9: text 1 to 2000 characters. Chat is outside the task's version, so there is no If-Match. The author's own read marker moves to the message.</summary>
public sealed record PostTaskMessageCommand(Guid TaskId, string Text) : ICommand<TaskMessageResponse>;
