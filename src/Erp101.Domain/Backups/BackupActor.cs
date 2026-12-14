namespace Erp101.Domain.Backups;

/// <summary>The administrator who started a backup or restore, or <see cref="System"/> for a scheduled backup (B16).</summary>
public sealed record BackupActor(Guid Id, string Name)
{
    /// <summary>B16: the author of a scheduled backup.</summary>
    public static readonly BackupActor System = new(Guid.Empty, "النظام");
}
