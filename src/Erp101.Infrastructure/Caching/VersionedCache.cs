using System.Collections.Concurrent;
using Erp101.Application.Abstractions.Caching;

namespace Erp101.Infrastructure.Caching;

/// <summary>
/// <see cref="IVersionedCache"/> over <see cref="ICacheService"/>. The area's version is a random token kept in Redis, so every
/// API instance sees an invalidation. The token is read before the value is computed: a change committed while computing
/// leaves the result under the old token, where nobody looks for it again.
/// </summary>
internal sealed class VersionedCache(ICacheService cache, InFlightRequests inFlight) : IVersionedCache
{
    private static readonly TimeSpan VersionLifetime = TimeSpan.FromDays(7);

    public async Task<T> GetOrCreateAsync<T>(
        string area, string key, TimeSpan lifetime, Func<CancellationToken, Task<T>> factory, CancellationToken cancellationToken = default)
    {
        var version = await cache.GetAsync<string>(VersionKey(area), cancellationToken) ?? await NewVersionAsync(area, cancellationToken);
        var entry = $"{area}:{version}:{key}";

        var cached = await cache.GetAsync<Envelope<T>>(entry, cancellationToken);
        if (cached is not null)
        {
            return cached.Value;
        }

        var mine = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var shared = inFlight.Tasks.GetOrAdd(entry, mine.Task);
        if (shared != mine.Task)
        {
            return (T)(await shared.WaitAsync(cancellationToken))!;
        }

        // This caller computes, on its own DbContext, and must finish even if its request is aborted: others are waiting.
        try
        {
            var value = await factory(CancellationToken.None);
            await cache.SetAsync(entry, new Envelope<T>(value), lifetime, CancellationToken.None);
            mine.SetResult(value);
            return value;
        }
        catch (Exception exception)
        {
            mine.SetException(exception);
            _ = mine.Task.Exception; // observed here too, in case nobody else was waiting
            throw;
        }
        finally
        {
            inFlight.Tasks.TryRemove(entry, out _);
        }
    }

    public Task InvalidateAsync(string area, CancellationToken cancellationToken = default) => NewVersionAsync(area, cancellationToken);

    private async Task<string> NewVersionAsync(string area, CancellationToken cancellationToken)
    {
        var version = Guid.NewGuid().ToString("N");
        await cache.SetAsync(VersionKey(area), version, VersionLifetime, cancellationToken);
        return version;
    }

    private static string VersionKey(string area) => $"version:{area}";

    private sealed record Envelope<T>(T Value);
}
