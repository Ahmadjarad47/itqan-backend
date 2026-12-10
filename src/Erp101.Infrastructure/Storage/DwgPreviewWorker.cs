using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Storage;

/// <summary>
/// V1: calls <see cref="DwgPreviewProcessor"/> in a loop for the life of the host. A database or storage that is down, or any other error, is logged and
/// tried again later; nothing here ever stops the host.
/// </summary>
public sealed class DwgPreviewWorker(IServiceScopeFactory scopes, ILogger<DwgPreviewWorker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleWait = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ErrorWait = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let the host finish starting (migrations run before this in the same process).
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = IdleWait;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<DwgPreviewProcessor>().ProcessNextAsync(stoppingToken);
                wait = outcome switch
                {
                    DwgPreviewOutcome.Processed => TimeSpan.Zero,
                    DwgPreviewOutcome.StorageUnavailable => ErrorWait,
                    _ => IdleWait,
                };
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The DWG preview worker failed; trying again in {Seconds} s", ErrorWait.TotalSeconds);
                wait = ErrorWait;
            }

            if (wait > TimeSpan.Zero)
            {
                try
                {
                    await Task.Delay(wait, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }
}
