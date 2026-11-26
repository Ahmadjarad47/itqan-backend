using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.DeleteTask;

/// <summary>T10: only while the task is sent and its assignee has not seen it (409 Task.Started).</summary>
public sealed record DeleteTaskCommand(Guid Id, uint ExpectedVersion) : ICommand;
