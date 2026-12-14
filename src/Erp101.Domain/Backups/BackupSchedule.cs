namespace Erp101.Domain.Backups;

/// <summary>Spec 20, B16 and B17: when the system makes its next scheduled backup, and which scheduled backups it deletes.</summary>
public static class BackupSchedule
{
    /// <summary>B16: a failed scheduled backup is tried again after this long, not at every check.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromHours(1);

    /// <summary>
    /// B16: a scheduled backup is due when none is running, the last one that finished well is at least <paramref name="every"/> old (or there is
    /// none), and the last attempt (ready or failed) is at least <see cref="RetryAfter"/> old. "The last one that finished well" is the later of
    /// <paramref name="lastScheduled"/> (remembered apart from the backups) and the newest ready scheduled backup listed, so deleting a scheduled
    /// backup does not make the next one due early. Manual and before-restore backups do not count.
    /// </summary>
    public static bool IsDue(IEnumerable<BackupManifest> backups, DateTimeOffset? lastScheduled, DateTimeOffset now, TimeSpan every)
    {
        var scheduled = backups.Where(b => b.Kind == BackupKind.Scheduled).ToList();
        if (scheduled.Any(b => b.Status == BackupStatus.Running))
        {
            return false;
        }

        var lastReady = scheduled.Where(b => b.IsReady).Select(b => (DateTimeOffset?)b.CreatedAt).Append(lastScheduled).Max();
        if (lastReady is { } last && now - last < every)
        {
            return false;
        }

        return scheduled.Select(b => (DateTimeOffset?)b.CreatedAt).Max() is not { } lastAttempt || now - lastAttempt >= RetryAfter;
    }

    /// <summary>B17: a failed backup (no archive) is deleted once it is this old.</summary>
    public static readonly TimeSpan KeepFailed = TimeSpan.FromDays(1);

    /// <summary>
    /// B17: the server keeps the newest <paramref name="keep"/> ready backups of any kind (manual, scheduled, before-restore); older ready ones
    /// and failed ones older than <see cref="KeepFailed"/> are deleted. A running backup never is. <paramref name="keep"/> 0 or less keeps everything.
    /// </summary>
    public static IReadOnlyList<BackupManifest> ToPrune(IEnumerable<BackupManifest> backups, int keep, DateTimeOffset now)
    {
        if (keep <= 0)
        {
            return [];
        }

        var list = backups.ToList();
        var oldReady = list.Where(b => b.IsReady).OrderByDescending(b => b.CreatedAt).Skip(keep);
        var oldFailed = list.Where(b => b.Status == BackupStatus.Failed && now - b.CreatedAt >= KeepFailed);
        return [.. oldReady.Concat(oldFailed).OrderBy(b => b.CreatedAt)];
    }
}
