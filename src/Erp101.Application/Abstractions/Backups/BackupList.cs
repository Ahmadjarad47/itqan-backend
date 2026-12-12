using Erp101.Domain.Backups;

namespace Erp101.Application.Abstractions.Backups;

/// <summary>The list of the backups screen. <paramref name="Busy"/> is null when nothing is running.</summary>
public sealed record BackupList(IReadOnlyList<BackupManifest> Items, long FreeBytes, BackupBusy? Busy);
