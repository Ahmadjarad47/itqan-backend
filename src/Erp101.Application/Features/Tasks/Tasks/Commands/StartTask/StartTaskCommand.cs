using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.StartTask;

/// <summary>T2: the assignee starts an accepted task.</summary>
public sealed record StartTaskCommand(Guid Id, uint ExpectedVersion) : ICommand<TaskResponse>;
