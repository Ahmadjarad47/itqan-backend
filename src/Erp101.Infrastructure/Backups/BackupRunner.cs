using System.Reflection;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Backups;
using Erp101.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Backups;

/// <summary>The work of one backup (spec 20 B3): dump, read the dump back, pack the archive, read it back, and only then give it its final name.</summary>
internal sealed class BackupRunner(
    BackupStore store,
    PostgresTools tools,
    IFileStorage storage,
    BackupAudit audit,
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<BackupRunner> logger)
{
    /// <summary>Every object of the bucket, in key order.</summary>
    public async Task<IReadOnlyList<StoredObject>> ListObjectsAsync(CancellationToken cancellationToken)
    {
        var all = new List<StoredObject>();
        string? token = null;
        do
        {
            var page = await storage.ListKeysAsync(token, cancellationToken);
            if (page.IsFailure)
            {
                throw new BackupFailedException(BackupErrors.StorageUnavailable.Description);
            }

            all.AddRange(page.Value.Items);
            token = page.Value.NextToken;
        }
        while (token is not null);

        return all;
    }

    public async Task<long> DatabaseBytesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Database.SqlQueryRaw<long>("SELECT pg_database_size(current_database())::bigint AS \"Value\"").SingleAsync(cancellationToken);
    }

    public async Task<string?> LastMigrationAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).LastOrDefault();
    }

    public async Task<IReadOnlyList<string>> KnownMigrationsAsync()
    {
        await using var scope = scopes.CreateAsyncScope();
        return [.. scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.GetMigrations()];
    }

    public static string AppVersion()
    {
        var version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(BackupRunner).Assembly.GetName().Version?.ToString()
            ?? string.Empty;
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 ? version[..plus] : version;
    }

    /// <summary>Runs the backup of <paramref name="manifest"/> (status running) and saves the manifest as ready or failed. Never throws except on cancellation of the host.</summary>
    public async Task<BackupManifest> RunAsync(BackupManifest manifest, CancellationToken cancellationToken)
    {
        var dump = store.DumpWorkPath(manifest.Name, "backup");
        var part = store.PartPath(manifest.Name);
        try
        {
            var objects = await ListObjectsAsync(cancellationToken);
            await tools.DumpAsync(dump, cancellationToken);
            await tools.VerifyDumpAsync(dump, cancellationToken);
            var dumpBytes = new FileInfo(dump).Length;

            var written = await BackupArchive.WriteAsync(
                part,
                dump,
                objects,
                (count, bytes) => manifest.Succeeded(time.GetUtcNow(), dumpBytes, count, bytes),
                (key, token) => storage.OpenReadAsync(key, token),
                cancellationToken);

            await BackupArchive.VerifyAsync(part, dumpBytes, written.FileCount, cancellationToken);
            File.Move(part, store.ArchivePath(manifest.Name), overwrite: true);

            var ready = manifest.Succeeded(time.GetUtcNow(), dumpBytes, written.FileCount, written.FileBytes);
            await store.SaveAsync(ready, CancellationToken.None);
            if (ready.Kind == BackupKind.Scheduled)
            {
                await store.SaveLastScheduledAsync(ready.CreatedAt, CancellationToken.None); // B16
            }

            await audit.CreatedAsync(ready, CancellationToken.None);
            return ready;
        }
        catch (OperationCanceledException)
        {
            return await FailAsync(manifest, "توقف الخادم قبل اكتمال النسخة الاحتياطية.");
        }
        catch (BackupFailedException ex)
        {
            return await FailAsync(manifest, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Backup {Name} failed", manifest.Name);
            return await FailAsync(manifest, "حدث خطأ غير متوقع أثناء إنشاء النسخة الاحتياطية. راجع سجل الخادم.");
        }
        finally
        {
            store.DeleteQuietly(dump);
        }
    }

    private async Task<BackupManifest> FailAsync(BackupManifest manifest, string reason)
    {
        store.DeletePartial(manifest.Name);
        var failed = manifest.Failed(time.GetUtcNow(), reason);
        await store.SaveAsync(failed, CancellationToken.None);
        return failed;
    }
}
