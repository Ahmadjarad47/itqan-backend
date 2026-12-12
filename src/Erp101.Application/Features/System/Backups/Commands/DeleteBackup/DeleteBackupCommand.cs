using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.System.Backups.Commands.DeleteBackup;

/// <summary>B5: a running backup cannot be deleted.</summary>
public sealed record DeleteBackupCommand(Guid Id) : ICommand;
