namespace Erp101.Domain.Backups;

/// <summary>The administrator who started a backup or restore.</summary>
public sealed record BackupActor(Guid Id, string Name);
