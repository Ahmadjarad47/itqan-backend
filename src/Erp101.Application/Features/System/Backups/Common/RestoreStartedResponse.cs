namespace Erp101.Application.Features.System.Backups.Common;

/// <summary><paramref name="RestoreBackupId"/> is the <c>before-restore</c> backup the system makes before it restores (B8); the screen polls it, then watches the maintenance status.</summary>
public sealed record RestoreStartedResponse(Guid RestoreBackupId);
