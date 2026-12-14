using Erp101.Domain.Backups;

namespace Erp101.Domain.UnitTests.Backups;

/// <summary>Spec 20, B16 (when a scheduled backup is due) and B17 (which scheduled backups are deleted).</summary>
public sealed class BackupScheduleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Every = TimeSpan.FromHours(12);

    private static BackupManifest Backup(BackupKind kind, BackupStatus status, TimeSpan age) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = BackupNaming.NameAt(Now - age),
        Kind = kind,
        Status = status,
        CreatedAt = Now - age,
        CreatedBy = BackupActor.System,
    };

    private static BackupManifest Scheduled(TimeSpan age, BackupStatus status = BackupStatus.Ready) => Backup(BackupKind.Scheduled, status, age);

    [Fact]
    public void With_no_scheduled_backup_one_is_due_and_manual_ones_do_not_count()
    {
        Assert.True(BackupSchedule.IsDue([], null, Now, Every));
        Assert.True(BackupSchedule.IsDue([Backup(BackupKind.Manual, BackupStatus.Ready, TimeSpan.FromMinutes(5))], null, Now, Every));
        Assert.True(BackupSchedule.IsDue([Backup(BackupKind.BeforeRestore, BackupStatus.Ready, TimeSpan.FromMinutes(5))], null, Now, Every));
    }

    [Fact]
    public void A_ready_scheduled_backup_younger_than_the_interval_means_not_due_and_one_as_old_means_due()
    {
        Assert.False(BackupSchedule.IsDue([Scheduled(TimeSpan.FromHours(11.9))], null, Now, Every));
        Assert.True(BackupSchedule.IsDue([Scheduled(TimeSpan.FromHours(12))], null, Now, Every));
        Assert.False(BackupSchedule.IsDue([Scheduled(TimeSpan.FromHours(30)), Scheduled(TimeSpan.FromHours(1))], null, Now, Every));
    }

    [Fact]
    public void Deleting_the_scheduled_backups_does_not_make_the_next_one_due_early()
    {
        // The last good one was 20 minutes ago and has since been deleted: only the remembered time knows it.
        Assert.False(BackupSchedule.IsDue([], Now - TimeSpan.FromMinutes(20), Now, Every));
        Assert.False(BackupSchedule.IsDue([Backup(BackupKind.Manual, BackupStatus.Ready, TimeSpan.FromMinutes(1))], Now - TimeSpan.FromHours(11), Now, Every));
        Assert.True(BackupSchedule.IsDue([], Now - TimeSpan.FromHours(12), Now, Every));

        // The later of the remembered time and the listed backups counts.
        Assert.False(BackupSchedule.IsDue([Scheduled(TimeSpan.FromHours(2))], Now - TimeSpan.FromHours(30), Now, Every));
    }

    [Fact]
    public void A_running_scheduled_backup_means_not_due()
    {
        Assert.False(BackupSchedule.IsDue([Scheduled(TimeSpan.FromHours(20), BackupStatus.Running)], null, Now, Every));
    }

    [Fact]
    public void A_failed_scheduled_backup_is_tried_again_after_an_hour_not_at_every_check()
    {
        var old = Scheduled(TimeSpan.FromHours(13));

        Assert.False(BackupSchedule.IsDue([old, Scheduled(TimeSpan.FromMinutes(20), BackupStatus.Failed)], null, Now, Every));
        Assert.True(BackupSchedule.IsDue([old, Scheduled(TimeSpan.FromMinutes(61), BackupStatus.Failed)], null, Now, Every));
    }

    [Fact]
    public void Only_scheduled_backups_beyond_the_newest_kept_are_deleted_never_running_manual_or_before_restore_ones()
    {
        var newest = Scheduled(TimeSpan.FromHours(1));
        var middle = Scheduled(TimeSpan.FromHours(13), BackupStatus.Failed);
        var oldest = Scheduled(TimeSpan.FromHours(25));
        var running = Scheduled(TimeSpan.FromHours(40), BackupStatus.Running);
        var manual = Backup(BackupKind.Manual, BackupStatus.Ready, TimeSpan.FromDays(30));
        var safety = Backup(BackupKind.BeforeRestore, BackupStatus.Ready, TimeSpan.FromDays(30));
        BackupManifest[] all = [oldest, manual, newest, running, safety, middle];

        Assert.Equal([middle.Id, oldest.Id], BackupSchedule.ToPrune(all, 1).Select(b => b.Id));
        Assert.Empty(BackupSchedule.ToPrune(all, 3));
        Assert.Equal(3, BackupSchedule.ToPrune(all, 0).Count);
    }
}
