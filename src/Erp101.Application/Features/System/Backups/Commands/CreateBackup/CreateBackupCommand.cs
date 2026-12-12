using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Backups;

namespace Erp101.Application.Features.System.Backups.Commands.CreateBackup;

/// <summary>Starts a manual backup in the background; the result is its running manifest (B2, B4).</summary>
public sealed record CreateBackupCommand : ICommand<BackupManifest>;
