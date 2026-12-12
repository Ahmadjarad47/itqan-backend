using Erp101.Domain.Backups;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// Work waiting for <see cref="BackupWorker"/>. The job owns the operation lock (B2) until the worker disposes it.
/// <paramref name="Target"/> is the backup a restore restores from; <paramref name="Manifest"/> is the backup being written (for a restore, its safety backup).
/// </summary>
internal sealed record BackupJob(BackupManifest Manifest, BackupManifest? Target, BackupActor Actor, BackupLock.Lease Lease)
{
    public bool IsRestore => Target is not null;
}
