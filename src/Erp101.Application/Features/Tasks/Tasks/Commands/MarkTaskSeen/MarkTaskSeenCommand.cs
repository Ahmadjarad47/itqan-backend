using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.MarkTaskSeen;

/// <summary>The assignee opened the task (clears its "new task" notice). Idempotent, so it takes no version.</summary>
public sealed record MarkTaskSeenCommand(Guid Id) : ICommand;
