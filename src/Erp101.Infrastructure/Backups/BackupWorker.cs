using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// Runs the backups and restores the requests queued, one at a time, for the life of the host. At start it cleans up after a process that died (see <see cref="BackupRecovery"/>).
/// </summary>
internal sealed class BackupWorker(
    BackupQueue queue,
    BackupRecovery recovery,
    BackupRunner backups,
    RestoreRunner restores,
    ILogger<BackupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        await recovery.RecoverAsync();

        try
        {
            await foreach (var job in queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    if (job.IsRestore)
                    {
                        await restores.RunAsync(job, stoppingToken);
                    }
                    else
                    {
                        await backups.RunAsync(job.Manifest, stoppingToken);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "The backup job {Name} ended with an error", job.Manifest.Name);
                }
                finally
                {
                    await job.Lease.DisposeAsync();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // the host is stopping
        }
    }
}
