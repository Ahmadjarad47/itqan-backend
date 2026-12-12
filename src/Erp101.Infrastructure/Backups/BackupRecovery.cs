using Erp101.Application.Abstractions.Backups;
using Erp101.Domain.Backups;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// What the host does when it starts (spec 20 §2): a backup left <c>running</c> by a process that stopped is marked <c>failed</c> and its partial files
/// go, and a lock or maintenance flag left in Redis is cleared. One API instance is assumed to be starting: with several, a start would end
/// the others' running operation.
/// </summary>
public sealed class BackupRecovery(BackupStore store, BackupLock gate, MaintenanceState maintenance, TimeProvider time, ILogger<BackupRecovery> logger)
{
    public async Task RecoverAsync()
    {
        try
        {
            store.EnsureDirectory();
            foreach (var manifest in (await store.ListAsync(CancellationToken.None)).Where(m => m.Status == BackupStatus.Running))
            {
                store.DeletePartial(manifest.Name);
                await store.SaveAsync(manifest.Failed(time.GetUtcNow(), "توقفت العملية قبل اكتمالها (أُعيد تشغيل الخادم)."), CancellationToken.None);
                logger.LogWarning("The backup {Name} was left running by a stopped process and is now marked failed", manifest.Name);
            }

            await gate.ClearAsync();
            await maintenance.ClearAsync(new MaintenanceOutcome(
                MaintenanceOutcome.Failed, time.GetUtcNow(), Guid.Empty, string.Empty, null, "توقفت الاستعادة قبل اكتمالها (أُعيد تشغيل الخادم)."));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Cleaning up unfinished backups at start failed");
        }
    }
}
