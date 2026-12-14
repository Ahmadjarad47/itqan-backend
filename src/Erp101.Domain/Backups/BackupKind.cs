namespace Erp101.Domain.Backups;

/// <summary>Spec 20: who asked for the backup. Serialized as kebab-case text (manual, before-restore, scheduled).</summary>
public enum BackupKind
{
    Manual = 0,

    /// <summary>The safety copy the system makes of its current state before restoring another backup (B8).</summary>
    BeforeRestore = 1,

    /// <summary>B16: made by the system on its schedule (every 12 hours by default); the only kind deleted automatically (B17).</summary>
    Scheduled = 2,
}
