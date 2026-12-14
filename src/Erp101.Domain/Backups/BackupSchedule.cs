namespace Erp101.Domain.Backups;

/// <summary>Spec 20, B16 and B17: when the system makes its next scheduled backup, and which scheduled backups it deletes.</summary>
public static class BackupSchedule
{
    /// <summary>B16: a failed scheduled backup is tried again after this long, not at every check.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromHours(1);

    /// <summary>
    /// B16: a scheduled backup is due when none is running, the newest ready one is at least <paramref name="every"/> old (or there is none),
    /// and the last attempt (ready or failed) is at least <see cref="RetryAfter"/> old. Manual and before-restore backups do not count.
    /// </summary>
    public static bool IsDue(IEnumerable<BackupManifest> backups, DateTimeOffset now, TimeSpan every)
    {
        var scheduled = backups.Where(b => b.Kind == BackupKind.Scheduled).ToList();
        if (scheduled.Any(b => b.Status == BackupStatus.Running))
        {
            return false;
        }

        if (scheduled.Where(b => b.IsReady).Select(b => (DateTimeOffset?)b.CreatedAt).Max() is { } lastReady && now - lastReady < every)
        {
            return false;
        }

        return scheduled.Select(b => (DateTimeOffset?)b.CreatedAt).Max() is not { } lastAttempt || now - lastAttempt >= RetryAfter;
    }

    /// <summary>B17: the scheduled backups beyond the newest <paramref name="keep"/> (ready or failed, never running); manual and before-restore ones are never deleted.</summary>
    public static IReadOnlyList<BackupManifest> ToPrune(IEnumerable<BackupManifest> backups, int keep) =>
        [.. backups
            .Where(b => b.Kind == BackupKind.Scheduled && b.Status != BackupStatus.Running)
            .OrderByDescending(b => b.CreatedAt)
            .Skip(Math.Max(0, keep))];
}
