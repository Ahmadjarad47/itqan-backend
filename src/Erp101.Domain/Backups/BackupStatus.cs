namespace Erp101.Domain.Backups;

/// <summary>Serialized as kebab-case text (running, ready, failed).</summary>
public enum BackupStatus
{
    Running = 0,
    Ready = 1,
    Failed = 2,
}
