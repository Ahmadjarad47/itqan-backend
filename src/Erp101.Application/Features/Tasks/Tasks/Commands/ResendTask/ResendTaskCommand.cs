using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.ResendTask;

/// <summary>T5: a returned task goes out again, to the same or another person of a department.</summary>
public sealed record ResendTaskCommand(Guid Id, Guid DepartmentId, Guid AssigneeId, string? Note, uint ExpectedVersion) : ICommand<TaskResponse>;
