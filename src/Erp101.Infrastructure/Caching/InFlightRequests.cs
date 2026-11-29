using System.Collections.Concurrent;

namespace Erp101.Infrastructure.Caching;

/// <summary>The computations of <see cref="VersionedCache"/> running in this process, one per cache entry.</summary>
internal sealed class InFlightRequests
{
    public ConcurrentDictionary<string, Task<object?>> Tasks { get; } = new();
}
