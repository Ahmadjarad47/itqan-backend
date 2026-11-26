using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.ReturnTask;

/// <summary>T2, T4: the assignee returns a sent task to the manager with a reason; the note is required for <c>other</c>.</summary>
public sealed record ReturnTaskCommand(Guid Id, TaskRejectReason Reason, string? Note, uint ExpectedVersion) : ICommand<TaskResponse>;
