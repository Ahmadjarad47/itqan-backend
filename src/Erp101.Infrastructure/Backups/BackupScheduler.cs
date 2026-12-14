using Erp101.Domain.Backups;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// Spec 20, B16 and B17: every <see cref="BackupOptions.ScheduleCheckMinutes"/> it looks whether a scheduled backup (database + every file) is
/// due and starts it through <see cref="BackupService"/>, then keeps only the newest <see cref="BackupOptions.KeepOnServer"/> backups on the server (B17).
/// The first look is one interval after start, so it never races <see cref="BackupRecovery"/>. A busy system or a full disk only waits for the
/// next look. Public (with an internal constructor) so that the integration tests can drive <see cref="TickAsync"/>.
/// </summary>
public sealed class BackupScheduler : BackgroundService
{
    private readonly BackupService _backups;
    private readonly BackupStore _store;
    private readonly IOptions<BackupOptions> _options;
    private readonly TimeProvider _time;
    private readonly ILogger<BackupScheduler> _logger;

    internal BackupScheduler(BackupService backups, BackupStore store, IOptions<BackupOptions> options, TimeProvider time, ILogger<BackupScheduler> logger)
    {
        _backups = backups;
        _store = store;
        _options = options;
        _time = time;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = _options.Value;
        if (settings.ScheduleHours <= 0)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, settings.ScheduleCheckMinutes)), _time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await TickAsync(TimeSpan.FromHours(settings.ScheduleHours), settings.KeepOnServer, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // the host is stopping
        }
    }

    /// <summary>One look: start a scheduled backup when it is due (B16), then prune (B17). Never throws except on cancellation.</summary>
    public async Task TickAsync(TimeSpan every, int keep, CancellationToken cancellationToken)
    {
        try
        {
            var backups = await _store.ListAsync(cancellationToken);
            var lastScheduled = await _store.LastScheduledAsync(cancellationToken);
            if (BackupSchedule.IsDue(backups, lastScheduled, _time.GetUtcNow(), every))
            {
                var started = await _backups.StartScheduledBackupAsync(cancellationToken);
                if (started.IsFailure && _logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("The scheduled backup did not start: {Code}", started.Error.Code);
                }
                else if (started.IsSuccess && _logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Scheduled backup {Name} started", started.Value.Name);
                }
            }

            var pruned = await _backups.PruneAsync(keep, cancellationToken);
            if (pruned > 0 && _logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Deleted {Count} old backup(s) from the server", pruned);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "The backup schedule check failed");
        }
    }
}
