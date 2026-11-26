using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Tasks.Chat.Commands.MarkTaskChatRead;

/// <summary>T9: the caller has read everything in the task's chat so far.</summary>
public sealed record MarkTaskChatReadCommand(Guid TaskId) : ICommand;
