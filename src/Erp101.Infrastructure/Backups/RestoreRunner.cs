using Erp101.Application.Abstractions.Backups;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Backups;
using Erp101.Infrastructure.Persistence;
using Erp101.Infrastructure.Realtime;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// The work of one restore (spec 20 B7 to B12, B14): the safety backup, the dump out of the archive, then maintenance, the database in one
/// transaction, the migrations, the files, and the clean-up of every sign-in. Whatever happens, maintenance ends and the outcome is kept.
/// </summary>
internal sealed class RestoreRunner(
    BackupRunner backups,
    BackupStore store,
    PostgresTools tools,
    IFileStorage storage,
    MaintenanceState maintenance,
    BackupAudit audit,
    IServiceScopeFactory scopes,
    IConnectionMultiplexer redis,
    IHubContext<LiveHub> hub,
    LiveConnections connections,
    IOptions<BackupOptions> options,
    TimeProvider time,
    ILogger<RestoreRunner> logger)
{
    private const string DatabaseRestoredMessage = "استُعيدت قاعدة البيانات لكن لم تكتمل الاستعادة";

    public async Task RunAsync(BackupJob job, CancellationToken cancellationToken)
    {
        var target = job.Target!;
        var archive = store.ArchivePath(target.Name);
        var dump = store.DumpWorkPath(target.Name, "restore");
        BackupManifest? safety = null;
        string? failure = null;
        var databaseRestored = false;

        try
        {
            // B8: nothing is touched unless the system's current state is safe on disk first.
            safety = await backups.RunAsync(job.Manifest, cancellationToken);
            if (safety.Status != BackupStatus.Ready)
            {
                throw new BackupFailedException($"تعذّر إنشاء النسخة الاحتياطية قبل الاستعادة فلم يتغيّر شيء: {safety.Error}");
            }

            if (!File.Exists(archive))
            {
                throw new BackupFailedException("ملف النسخة الاحتياطية غير موجود على الخادم.");
            }

            // A damaged archive or dump is found now, while the system is still up.
            await BackupArchive.ExtractDumpAsync(archive, dump, cancellationToken);
            await tools.VerifyDumpAsync(dump, cancellationToken);

            await maintenance.EnterAsync("restore", time.GetUtcNow());
            await TellClientsAsync();
            await maintenance.WaitForRequestsAsync(TimeSpan.FromSeconds(options.Value.DrainSeconds), cancellationToken);
            await EndOtherSessionsAsync(cancellationToken);
            NpgsqlConnection.ClearAllPools();

            await tools.RestoreAsync(dump, cancellationToken); // B10: one transaction, an error leaves the database as it was
            databaseRestored = true;
            NpgsqlConnection.ClearAllPools();

            await MigrateAsync(cancellationToken); // an older backup is brought up to this version
            await RestoreFilesAsync(archive, cancellationToken); // B11
        }
        catch (OperationCanceledException)
        {
            failure = "توقف الخادم أثناء الاستعادة.";
        }
        catch (BackupFailedException ex)
        {
            failure = ex.Message;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Restore of {Name} failed", target.Name);
            failure = "حدث خطأ غير متوقع أثناء الاستعادة. راجع سجل الخادم.";
        }
        finally
        {
            store.DeleteQuietly(dump);
        }

        if (databaseRestored)
        {
            failure = await SignEveryoneOutAsync() is { } cleanup ? (failure is null ? cleanup : failure + " " + cleanup) : failure;
            if (failure is not null)
            {
                failure = $"{DatabaseRestoredMessage}: {failure}" + (safety is null ? string.Empty : $" يمكن الرجوع إلى النسخة \"{safety.Name}\".");
            }
        }

        var outcome = new MaintenanceOutcome(
            failure is null ? MaintenanceOutcome.Succeeded : MaintenanceOutcome.Failed,
            time.GetUtcNow(),
            target.Id,
            target.Name,
            safety?.Id ?? job.Manifest.Id,
            failure);

        // B14: after the restore, so the row is in the restored database.
        await audit.RestoredAsync(target, job.Actor, outcome.Status, safety?.Name ?? job.Manifest.Name, failure, CancellationToken.None);
        await maintenance.LeaveAsync(outcome);
    }

    private async Task TellClientsAsync()
    {
        try
        {
            await hub.Clients.All.SendAsync(LiveHub.MaintenanceEvent, new { operation = "restore" });
            await connections.CloseAllAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not tell the live clients about the restore");
        }
    }

    private async Task EndOtherSessionsAsync(CancellationToken cancellationToken)
    {
        await using var connection = tools.OpenUnpooledConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = current_database() AND pid <> pg_backend_pid() AND backend_type = 'client backend'",
            connection);
        await command.ExecuteScalarAsync(cancellationToken);
    }

    private async Task MigrateAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Migrating the restored database failed");
            throw new BackupFailedException("تعذّر تحديث قاعدة البيانات المستعادة إلى إصدار النظام الحالي.", ex);
        }
    }

    private async Task RestoreFilesAsync(string archive, CancellationToken cancellationToken)
    {
        var kept = new HashSet<string>(StringComparer.Ordinal);
        await BackupArchive.ReadFilesAsync(
            archive,
            async (key, content) =>
            {
                var put = await storage.PutAsync(key, content, "application/octet-stream", cancellationToken);
                if (put.IsFailure)
                {
                    throw new BackupFailedException(BackupErrors.StorageUnavailable.Description);
                }

                kept.Add(key);
            },
            cancellationToken);

        // Then what the backup does not have goes: files uploaded since it was made.
        string? token = null;
        do
        {
            var page = await storage.ListKeysAsync(token, cancellationToken);
            if (page.IsFailure)
            {
                throw new BackupFailedException(BackupErrors.StorageUnavailable.Description);
            }

            foreach (var item in page.Value.Items.Where(i => !kept.Contains(i.Key)))
            {
                if ((await storage.DeleteAsync(item.Key, cancellationToken)).IsFailure)
                {
                    throw new BackupFailedException(BackupErrors.StorageUnavailable.Description);
                }
            }

            token = page.Value.NextToken;
        }
        while (token is not null);
    }

    /// <summary>B12: the restored database knows the old sign-ins, and so does the cache. Returns a message when something here failed.</summary>
    private async Task<string?> SignEveryoneOutAsync()
    {
        try
        {
            await using (var scope = scopes.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await db.Database.ExecuteSqlRawAsync("UPDATE people.refresh_tokens SET revoked_at = now() WHERE revoked_at IS NULL");
                await db.Database.ExecuteSqlRawAsync("UPDATE people.employees SET security_stamp = gen_random_uuid()::text");
            }

            await FlushCacheAsync();
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Signing everyone out after the restore failed");
            return "تعذّر إنهاء جلسات الدخول القديمة.";
        }
    }

    /// <summary>Everything the application cached, except the keys of the backup system itself (its lock, maintenance and download links).</summary>
    private async Task FlushCacheAsync()
    {
        var db = redis.GetDatabase();
        foreach (var endpoint in redis.GetEndPoints())
        {
            var server = redis.GetServer(endpoint);
            if (server.IsReplica)
            {
                continue;
            }

            foreach (var pattern in new[] { "erp101:*", "idem:*" })
            {
                await foreach (var key in server.KeysAsync(db.Database, pattern, pageSize: 500))
                {
                    if (!key.ToString().StartsWith("erp101:backup:", StringComparison.Ordinal))
                    {
                        await db.KeyDeleteAsync(key);
                    }
                }
            }
        }
    }
}
