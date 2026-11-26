using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.AcceptTask;

/// <summary>T2: the assignee accepts a sent task.</summary>
public sealed record AcceptTaskCommand(Guid Id, uint ExpectedVersion) : ICommand<TaskResponse>;
