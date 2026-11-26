using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.CompleteTask;

/// <summary>
/// T2, T7: the assignee completes an active task. For an operation task the operation is completed in the same save (its consumables
/// leave the stock); if a card is short nothing is saved.
/// </summary>
public sealed record CompleteTaskCommand(Guid Id, uint ExpectedVersion) : ICommand<TaskResponse>;
