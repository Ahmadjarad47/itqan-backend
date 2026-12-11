namespace Erp101.Application.Abstractions.Idempotency;

/// <summary>
/// Remembers what a request sent with an <c>Idempotency-Key</c> answered, so the same request sent again (a double click, a retry after
/// a lost answer) gets that answer back instead of creating a second record. Keys are per employee and expire.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Claims <paramref name="key"/> for a request with this <paramref name="fingerprint"/>: <see cref="IdempotencyState.Started"/> when
    /// it is the first, else what the earlier request with the key left (still running, finished, or a different request).
    /// A claim that is never completed expires after <paramref name="claimFor"/>.
    /// </summary>
    Task<IdempotencyBegin> BeginAsync(string key, string fingerprint, TimeSpan claimFor, CancellationToken cancellationToken);

    /// <summary>Keeps the answer of the request that holds the claim, for <paramref name="keepFor"/>.</summary>
    Task CompleteAsync(string key, string fingerprint, StoredResponse response, TimeSpan keepFor, CancellationToken cancellationToken);

    /// <summary>Gives the key back (the request failed or its answer is not kept): a retry with the same key runs again.</summary>
    Task AbandonAsync(string key, CancellationToken cancellationToken);
}

public enum IdempotencyState
{
    /// <summary>First request with the key: run it.</summary>
    Started,

    /// <summary>The same request is still running.</summary>
    InProgress,

    /// <summary>The key was used for a different request.</summary>
    Mismatch,

    /// <summary>The same request already finished: <see cref="IdempotencyBegin.Response"/> is its answer.</summary>
    Completed,
}

public sealed record IdempotencyBegin(IdempotencyState State, StoredResponse? Response = null);

/// <summary>A kept answer: status, the headers a client needs again, and the body.</summary>
public sealed record StoredResponse(int StatusCode, string? ContentType, string? Location, string? ETag, byte[] Body);
