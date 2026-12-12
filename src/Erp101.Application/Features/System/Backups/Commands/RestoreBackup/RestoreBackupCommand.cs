using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.System.Backups.Common;

namespace Erp101.Application.Features.System.Backups.Commands.RestoreBackup;

/// <summary>B6: <paramref name="ConfirmName"/> must equal the backup's name. The result carries the id of the safety backup made first (B8).</summary>
public sealed record RestoreBackupCommand(Guid Id, string ConfirmName) : ICommand<RestoreStartedResponse>;
