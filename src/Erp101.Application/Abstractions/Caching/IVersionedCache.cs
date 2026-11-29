namespace Erp101.Application.Abstractions.Caching;

/// <summary>
/// A shared cache for expensive reads whose answer is the same for every caller who may see it. Each entry belongs to an
/// area; changing anything in the area (see <see cref="InvalidateAsync"/>) makes all its entries unreachable at once.
/// Concurrent callers of the same missing entry share one computation.
/// </summary>
public interface IVersionedCache
{
    /// <summary>
    /// Returns the cached entry, or computes it with <c>factory</c>. The computation is not cancelled when one caller gives up,
    /// because others may be waiting for the same result. <c>lifetime</c> bounds how stale an entry can get if an invalidation
    /// is ever lost (for example while Redis is unreachable).
    /// </summary>
    Task<T> GetOrCreateAsync<T>(string area, string key, TimeSpan lifetime, Func<CancellationToken, Task<T>> factory, CancellationToken cancellationToken = default);

    Task InvalidateAsync(string area, CancellationToken cancellationToken = default);
}
