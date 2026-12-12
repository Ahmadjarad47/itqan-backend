namespace Erp101.Application.Abstractions.Backups;

/// <summary>
/// How the last restore ended. <paramref name="Status"/> is <c>succeeded</c> or <c>failed</c>; <paramref name="Message"/> says why it failed (and
/// where the <c>before-restore</c> backup is, when the database was already changed).
/// </summary>
public sealed record MaintenanceOutcome(string Status, DateTimeOffset FinishedAt, Guid BackupId, string BackupName, Guid? SafetyBackupId, string? Message)
{
    public const string Succeeded = "succeeded";
    public const string Failed = "failed";
}
