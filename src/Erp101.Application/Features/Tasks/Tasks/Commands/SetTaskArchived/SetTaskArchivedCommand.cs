using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.SetTaskArchived;

/// <summary>Archive or restore a task in the manager's list.</summary>
public sealed record SetTaskArchivedCommand(Guid Id, bool Archived, uint ExpectedVersion) : ICommand<TaskResponse>;
