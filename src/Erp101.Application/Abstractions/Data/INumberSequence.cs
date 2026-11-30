namespace Erp101.Application.Abstractions.Data;

/// <summary>A running number per key that is never given twice, even after the record that took it is deleted (spec 11, T5 and T15).</summary>
public interface INumberSequence
{
    /// <summary>The next number of <paramref name="key"/>, starting at 1. Concurrent callers get different numbers.</summary>
    Task<int> NextAsync(string key, CancellationToken cancellationToken);
}
