using System.Text.Json;
using Erp101.Application.Abstractions.Idempotency;
using StackExchange.Redis;

namespace Erp101.Infrastructure.Caching;

/// <summary>
/// One Redis string per key: <c>{"s":"p","f":...}</c> while the request runs, <c>{"s":"d",...}</c> with its answer once done.
/// Lua makes "claim if free, else read what is there" one step, so two identical requests sent together cannot both run.
/// </summary>
internal sealed class RedisIdempotencyStore(IConnectionMultiplexer redis) : IIdempotencyStore
{
    private const string Claim = """
        local held = redis.call('GET', KEYS[1])
        if not held then
            redis.call('SET', KEYS[1], ARGV[1], 'PX', ARGV[2])
            return ''
        end
        return held
        """;

    public async Task<IdempotencyBegin> BeginAsync(string key, string fingerprint, TimeSpan claimFor, CancellationToken cancellationToken)
    {
        var running = JsonSerializer.Serialize(new Entry("p", fingerprint));
        var held = (string?)await redis.GetDatabase().ScriptEvaluateAsync(Claim, [key], [running, (long)claimFor.TotalMilliseconds]);
        if (string.IsNullOrEmpty(held))
        {
            return new IdempotencyBegin(IdempotencyState.Started);
        }

        var entry = JsonSerializer.Deserialize<Entry>(held)!;
        if (entry.F != fingerprint)
        {
            return new IdempotencyBegin(IdempotencyState.Mismatch);
        }

        return entry.S == "d"
            ? new IdempotencyBegin(IdempotencyState.Completed, new StoredResponse(entry.Status, entry.ContentType, entry.Location, entry.ETag, Convert.FromBase64String(entry.Body ?? string.Empty)))
            : new IdempotencyBegin(IdempotencyState.InProgress);
    }

    public Task CompleteAsync(string key, string fingerprint, StoredResponse response, TimeSpan keepFor, CancellationToken cancellationToken)
    {
        var done = new Entry("d", fingerprint, response.StatusCode, response.ContentType, response.Location, response.ETag, Convert.ToBase64String(response.Body));
        return redis.GetDatabase().StringSetAsync(key, JsonSerializer.Serialize(done), keepFor);
    }

    public Task AbandonAsync(string key, CancellationToken cancellationToken) => redis.GetDatabase().KeyDeleteAsync(key);

    private sealed record Entry(string S, string F, int Status = 0, string? ContentType = null, string? Location = null, string? ETag = null, string? Body = null);
}
