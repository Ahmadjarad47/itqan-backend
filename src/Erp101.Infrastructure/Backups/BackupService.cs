using Erp101.Application.Abstractions.Backups;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// <see cref="IBackupService"/>: the rules a request meets before any work starts (B2, B4, B5, B7, B13) and the hand-over of the work to
/// <see cref="BackupWorker"/>. The administrator check (B1) is the handlers'.
/// </summary>
internal sealed class BackupService(
    BackupStore store,
    PostgresTools tools,
    BackupLock gate,
    BackupQueue queue,
    BackupRunner runner,
    DownloadLinks links,
    BackupAudit audit,
    TimeProvider time,
    ILogger<BackupService> logger) : IBackupService
{
    private const string UrlPath = "/api/v1/system/backups/download?token=";

    public async Task<BackupList> ListAsync(CancellationToken cancellationToken) =>
        new(await store.ListAsync(cancellationToken), store.FreeBytes(), await gate.BusyAsync()); // B15

    public Task<Result<BackupManifest>> StartBackupAsync(BackupActor actor, CancellationToken cancellationToken) =>
        StartAsync(BackupKind.Manual, actor, cancellationToken);

    /// <summary>B16: the scheduled backup, under the same rules as a manual one (B2, B4), by <see cref="BackupActor.System"/>.</summary>
    public Task<Result<BackupManifest>> StartScheduledBackupAsync(CancellationToken cancellationToken) =>
        StartAsync(BackupKind.Scheduled, BackupActor.System, cancellationToken);

    /// <summary>B17: deletes the backups beyond the newest <paramref name="keep"/> ready ones, and old failed ones; one a backup or restore is using stays. Returns how many went.</summary>
    public async Task<int> PruneAsync(int keep, CancellationToken cancellationToken)
    {
        var holder = await gate.CurrentAsync();
        var deleted = 0;
        foreach (var manifest in BackupSchedule.ToPrune(await store.ListAsync(cancellationToken), keep, time.GetUtcNow()))
        {
            if (holder is not null && (holder.BackupId == manifest.Id || holder.SourceId == manifest.Id))
            {
                continue;
            }

            store.Delete(manifest.Name);
            await audit.DeletedAsync(manifest, BackupActor.System, cancellationToken);
            deleted++;
        }

        return deleted;
    }

    private async Task<Result<BackupManifest>> StartAsync(BackupKind kind, BackupActor actor, CancellationToken cancellationToken)
    {
        var tooling = await tools.CheckAvailableAsync(cancellationToken);
        if (tooling.IsFailure)
        {
            return tooling.Error;
        }

        var id = Guid.CreateVersion7();
        var lease = await gate.TryAcquireAsync(new BackupLock.Holder("backup", id, time.GetUtcNow(), null)); // B2
        if (lease is null)
        {
            return BackupErrors.Busy;
        }

        try
        {
            if (await CheckDiskAsync(cancellationToken) is { } refused) // B4
            {
                await lease.DisposeAsync();
                return refused;
            }

            var manifest = await NewManifestAsync(id, kind, actor, cancellationToken);
            queue.Enqueue(new BackupJob(manifest, null, actor, lease));
            return manifest;
        }
        catch
        {
            await lease.DisposeAsync();
            throw;
        }
    }

    public async Task<Result<BackupManifest>> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await store.FindAsync(id, cancellationToken) is { } manifest ? manifest : BackupErrors.NotFound;

    public async Task<Result<BackupDownloadLink>> CreateDownloadLinkAsync(Guid id, BackupActor actor, CancellationToken cancellationToken)
    {
        var found = await GetAsync(id, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        if (!found.Value.IsReady || !File.Exists(store.ArchivePath(found.Value.Name)))
        {
            return BackupErrors.NotReady; // B5
        }

        var token = await links.IssueAsync(new DownloadLinks.Link(id, actor.Id, actor.Name));
        return new BackupDownloadLink(UrlPath + token, time.GetUtcNow() + links.Lifetime);
    }

    public async Task<Result<BackupDownload>> OpenDownloadAsync(string token, CancellationToken cancellationToken)
    {
        if (await links.SpendAsync(token) is not { } link
            || await store.FindAsync(link.BackupId, cancellationToken) is not { IsReady: true } manifest)
        {
            return BackupErrors.LinkInvalid; // B13
        }

        FileStream stream;
        try
        {
            stream = new FileStream(store.ArchivePath(manifest.Name), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, useAsync: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The archive of backup {Name} cannot be opened", manifest.Name);
            return BackupErrors.LinkInvalid;
        }

        await audit.DownloadedAsync(manifest, new BackupActor(link.ActorId, link.ActorName), cancellationToken);
        return new BackupDownload(stream, BackupNaming.ArchiveFile(manifest.Name), stream.Length);
    }

    public async Task<Result> DeleteAsync(Guid id, BackupActor actor, CancellationToken cancellationToken)
    {
        var found = await GetAsync(id, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        if (found.Value.Status == BackupStatus.Running)
        {
            return BackupErrors.Running; // B5
        }

        // The backup a restore is reading from, or writing, stays until it is done.
        if (await gate.CurrentAsync() is { } holder && (holder.BackupId == id || holder.SourceId == id))
        {
            return BackupErrors.Busy;
        }

        store.Delete(found.Value.Name);
        await audit.DeletedAsync(found.Value, actor, cancellationToken);
        return Result.Success();
    }

    public async Task<Result<Guid>> StartRestoreAsync(Guid id, BackupActor actor, CancellationToken cancellationToken)
    {
        var found = await GetAsync(id, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        var target = found.Value;
        if (!target.IsReady || !File.Exists(store.ArchivePath(target.Name)))
        {
            return BackupErrors.NotReady; // B5
        }

        if (!target.IsKnownTo(await runner.KnownMigrationsAsync()))
        {
            return BackupErrors.NewerVersion; // B7
        }

        var tooling = await tools.CheckAvailableAsync(cancellationToken);
        if (tooling.IsFailure)
        {
            return tooling.Error;
        }

        var safetyId = Guid.CreateVersion7();
        var lease = await gate.TryAcquireAsync(new BackupLock.Holder("restore", safetyId, time.GetUtcNow(), id)); // B2
        if (lease is null)
        {
            return BackupErrors.Busy;
        }

        try
        {
            if (await CheckDiskAsync(cancellationToken) is { } refused) // B4: the safety backup needs room too
            {
                await lease.DisposeAsync();
                return refused;
            }

            var safety = await NewManifestAsync(safetyId, BackupKind.BeforeRestore, actor, cancellationToken); // B8
            queue.Enqueue(new BackupJob(safety, target, actor, lease));
            return safetyId;
        }
        catch
        {
            await lease.DisposeAsync();
            throw;
        }
    }

    private async Task<Error?> CheckDiskAsync(CancellationToken cancellationToken)
    {
        var databaseBytes = await runner.DatabaseBytesAsync(cancellationToken);
        long fileBytes;
        try
        {
            fileBytes = (await runner.ListObjectsAsync(cancellationToken)).Sum(o => o.Size);
        }
        catch (BackupFailedException)
        {
            return BackupErrors.StorageUnavailable;
        }

        return BackupDiskEstimate.Fits(databaseBytes, fileBytes, store.FreeBytes()) ? null : BackupErrors.DiskFull;
    }

    private async Task<BackupManifest> NewManifestAsync(Guid id, BackupKind kind, BackupActor actor, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var manifest = new BackupManifest
        {
            Id = id,
            Name = BackupNaming.UniqueNameAt(now, store.NameTaken),
            Kind = kind,
            Status = BackupStatus.Running,
            CreatedAt = now,
            CreatedBy = actor,
            LastMigration = await runner.LastMigrationAsync(cancellationToken),
            AppVersion = BackupRunner.AppVersion(),
        };
        await store.SaveAsync(manifest, cancellationToken);
        return manifest;
    }
}
