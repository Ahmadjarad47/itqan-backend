using System.Text.Json;
using Erp101.Application.Abstractions.Backups;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Backups;

/// <summary>
/// B9: the system is in maintenance while a restore runs. The state is held in memory by the instance doing the restore and in Redis for the
/// others, which look at it at most once a second. It also counts the requests in flight, so a restore can wait for them before it ends the
/// database sessions.
/// </summary>
public sealed class MaintenanceState(IConnectionMultiplexer redis, TimeProvider time, ILogger<MaintenanceState> logger) : IMaintenanceState
{
    public const string ActiveKey = "erp101:backup:maintenance";
    public const string OutcomeKey = "erp101:backup:outcome";

    private static readonly TimeSpan MaxMaintenance = TimeSpan.FromHours(12);
    private static readonly TimeSpan OutcomeKept = TimeSpan.FromDays(1);
    private static readonly TimeSpan Refresh = TimeSpan.FromSeconds(1);

    private readonly object _sync = new();
    private MaintenanceStatus _local = MaintenanceStatus.Idle;
    private MaintenanceStatus _remote = MaintenanceStatus.Idle;
    private long _checkedAt = long.MinValue;
    private int _inFlight;

    private sealed record Active(string Operation, DateTimeOffset StartedAt);

    public async Task<MaintenanceStatus> GetAsync(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if (_local.Active)
            {
                return _local;
            }

            if (time.GetTimestamp() - _checkedAt < time.TimestampFrequency * Refresh.TotalSeconds)
            {
                return _remote;
            }
        }

        MaintenanceStatus status;
        try
        {
            var db = redis.GetDatabase();
            var active = await db.StringGetAsync(ActiveKey);
            var outcome = await db.StringGetAsync(OutcomeKey);
            var kept = outcome.IsNullOrEmpty ? null : JsonSerializer.Deserialize<MaintenanceOutcome>((string)outcome!, Json);
            status = active.IsNullOrEmpty
                ? new MaintenanceStatus(false, null, null, kept)
                : JsonSerializer.Deserialize<Active>((string)active!, Json) is { } a ? new MaintenanceStatus(true, a.Operation, a.StartedAt, kept) : MaintenanceStatus.Idle;
        }
        catch (Exception ex) when (ex is RedisException or JsonException)
        {
            // A cache that cannot be read must not take the whole API down.
            logger.LogWarning(ex, "The maintenance state could not be read from Redis");
            status = MaintenanceStatus.Idle;
        }

        lock (_sync)
        {
            _remote = status;
            _checkedAt = time.GetTimestamp();
        }

        return status;
    }

    /// <summary>The middleware's fast path: the state without Redis (this instance's own, or the last one read).</summary>
    public async Task<bool> IsActiveAsync(CancellationToken cancellationToken) => (await GetAsync(cancellationToken)).Active;

    public async Task EnterAsync(string operation, DateTimeOffset startedAt)
    {
        lock (_sync)
        {
            _local = new MaintenanceStatus(true, operation, startedAt, null);
        }

        await redis.GetDatabase().StringSetAsync(ActiveKey, JsonSerializer.Serialize(new Active(operation, startedAt), Json), MaxMaintenance);
    }

    /// <summary>Ends maintenance and keeps how it ended for the screens that waited.</summary>
    public async Task LeaveAsync(MaintenanceOutcome outcome)
    {
        try
        {
            var db = redis.GetDatabase();
            await db.StringSetAsync(OutcomeKey, JsonSerializer.Serialize(outcome, Json), OutcomeKept);
            await db.KeyDeleteAsync(ActiveKey);
        }
        finally
        {
            lock (_sync)
            {
                _local = MaintenanceStatus.Idle;
                _remote = new MaintenanceStatus(false, null, null, outcome);
                _checkedAt = time.GetTimestamp();
            }
        }
    }

    /// <summary>After a start: a restore of the process that died cannot still be running.</summary>
    public async Task ClearAsync(MaintenanceOutcome? outcome)
    {
        var db = redis.GetDatabase();
        if (await db.KeyDeleteAsync(ActiveKey) && outcome is not null)
        {
            await db.StringSetAsync(OutcomeKey, JsonSerializer.Serialize(outcome, Json), OutcomeKept);
        }
    }

    public void RequestStarted() => Interlocked.Increment(ref _inFlight);

    public void RequestEnded() => Interlocked.Decrement(ref _inFlight);

    /// <summary>Waits until the requests already running have ended, or <paramref name="limit"/> passes.</summary>
    public async Task WaitForRequestsAsync(TimeSpan limit, CancellationToken cancellationToken)
    {
        var until = time.GetUtcNow() + limit;
        while (Volatile.Read(ref _inFlight) > 0 && time.GetUtcNow() < until)
        {
            await Task.Delay(100, cancellationToken);
        }
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}
