using Erp101.Domain.Backups;
using Erp101.Domain.Common;

namespace Erp101.Application.Abstractions.Backups;

/// <summary>
/// Spec 20: the backup files of the server and the work on them. Implemented in Infrastructure (processes, the archive, the object store).
/// Whoever calls it has already passed B1 (administrator only); the rules B2 to B5, B7 to B13 live behind it.
/// </summary>
public interface IBackupService
{
    /// <summary>Every backup, newest first, with the free disk space and the operation running now.</summary>
    Task<BackupList> ListAsync(CancellationToken cancellationToken);

    /// <summary>B2, B4: starts a manual backup in the background and returns its running manifest.</summary>
    Task<Result<BackupManifest>> StartBackupAsync(BackupActor actor, CancellationToken cancellationToken);

    Task<Result<BackupManifest>> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>B13: a link good for one download within 60 seconds. B5: only for a ready backup.</summary>
    Task<Result<BackupDownloadLink>> CreateDownloadLinkAsync(Guid id, BackupActor actor, CancellationToken cancellationToken);

    /// <summary>B13: spends the token and opens the archive; B14 audits it.</summary>
    Task<Result<BackupDownload>> OpenDownloadAsync(string token, CancellationToken cancellationToken);

    /// <summary>B5, B14.</summary>
    Task<Result> DeleteAsync(Guid id, BackupActor actor, CancellationToken cancellationToken);

    /// <summary>B2, B4, B7, B8: starts the safety backup and then the restore in the background; the answer is the safety backup's id.</summary>
    Task<Result<Guid>> StartRestoreAsync(Guid id, BackupActor actor, CancellationToken cancellationToken);
}
