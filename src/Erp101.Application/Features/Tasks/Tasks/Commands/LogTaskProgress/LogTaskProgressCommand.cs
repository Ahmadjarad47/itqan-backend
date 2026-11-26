using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.LogTaskProgress;

/// <summary>
/// T6: a batch of work, only while the task is active. An operation task raises the operation's progress to the task's percent (never lowers it).
/// <paramref name="QualityOk"/> false is recorded on the task only.
/// </summary>
public sealed record LogTaskProgressCommand(Guid Id, decimal CompletedQuantity, bool QualityOk, string? Note, uint ExpectedVersion) : ICommand<TaskResponse>;
