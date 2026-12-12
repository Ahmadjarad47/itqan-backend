namespace Erp101.Application.Abstractions.Backups;

/// <summary>B2: the operation holding the system. <paramref name="Operation"/> is <c>backup</c> or <c>restore</c>.</summary>
public sealed record BackupBusy(string Operation, Guid BackupId, DateTimeOffset StartedAt);
