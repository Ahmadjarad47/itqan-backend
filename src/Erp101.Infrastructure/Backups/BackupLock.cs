using System.Text.Json;
using Erp101.Application.Abstractions.Backups;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// B2: one backup or restore at a time. A Redis key (seen by every API instance) and an in-process gate (cheap, and it holds if Redis is
/// slow). The key lives a few minutes and is renewed while the work runs, so a process that dies frees it by itself.
/// </summary>
public sealed class BackupLock(IConnectionMultiplexer redis) : IDisposable
{
    public const string Key = "erp101:backup:lock";

    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan Renew = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _gate = new(1, 1);

    private IConnectionMultiplexer Redis => redis;

    public void Dispose() => _gate.Dispose();

    /// <summary>What the lock records: the operation, the backup it makes, and for a restore the backup it restores from.</summary>
    public sealed record Holder(string Operation, Guid BackupId, DateTimeOffset StartedAt, Guid? SourceId);

    /// <summary>Null when something else is running.</summary>
    public async Task<Lease?> TryAcquireAsync(Holder holder)
    {
        if (!_gate.Wait(0))
        {
            return null;
        }

        try
        {
            var taken = await redis.GetDatabase().StringSetAsync(Key, JsonSerializer.Serialize(holder), Ttl, When.NotExists);
            if (!taken)
            {
                _gate.Release();
                return null;
            }

            return new Lease(this);
        }
        catch
        {
            _gate.Release();
            throw;
        }
    }

    public async Task<Holder?> CurrentAsync()
    {
        var value = await redis.GetDatabase().StringGetAsync(Key);
        return value.IsNullOrEmpty ? null : JsonSerializer.Deserialize<Holder>((string)value!);
    }

    public async Task<BackupBusy?> BusyAsync() =>
        await CurrentAsync() is { } holder ? new BackupBusy(holder.Operation, holder.BackupId, holder.StartedAt) : null;

    /// <summary>After a start: nothing of this process can still be running, so whatever lock is left belongs to the process that died.</summary>
    public Task ClearAsync() => redis.GetDatabase().KeyDeleteAsync(Key);

    /// <summary>Held while an operation runs; disposing frees both locks.</summary>
    public sealed class Lease : IAsyncDisposable
    {
        private readonly BackupLock _owner;
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _heartbeat;

        internal Lease(BackupLock owner)
        {
            _owner = owner;
            _heartbeat = Task.Run(BeatAsync);
        }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            await _heartbeat;
            _stop.Dispose();
            try
            {
                await _owner.Redis.GetDatabase().KeyDeleteAsync(Key);
            }
            finally
            {
                _owner._gate.Release();
            }
        }

        private async Task BeatAsync()
        {
            using var timer = new PeriodicTimer(Renew);
            try
            {
                while (await timer.WaitForNextTickAsync(_stop.Token))
                {
                    await _owner.Redis.GetDatabase().KeyExpireAsync(Key, Ttl);
                }
            }
            catch (OperationCanceledException)
            {
                // released
            }
            catch (RedisException)
            {
                // the next beat tries again
            }
        }
    }
}
