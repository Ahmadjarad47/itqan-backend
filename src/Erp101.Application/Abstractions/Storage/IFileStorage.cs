using Erp101.Domain.Common;

namespace Erp101.Application.Abstractions.Storage;

/// <summary>
/// Object storage for file bytes (MinIO through the S3 API). Every method answers with a <see cref="Result"/>: an unreachable store is
/// <c>File.StorageUnavailable</c> (503), a missing object is <c>File.NotFound</c>.
/// </summary>
public interface IFileStorage
{
    Task<Result> PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);

    /// <summary>The object's bytes; the caller disposes the stream.</summary>
    Task<Result<Stream>> OpenReadAsync(string key, CancellationToken cancellationToken);

    /// <summary>Spec 19, T4: a server-side copy of an object to another key; the bytes never pass through the API.</summary>
    Task<Result> CopyAsync(string sourceKey, string targetKey, CancellationToken cancellationToken);

    /// <summary>Spec 20, B3: every object of the bucket, one page at a time (pass the previous page's <c>NextToken</c>; null for the first page), in key order.</summary>
    Task<Result<StoredObjectPage>> ListKeysAsync(string? continuationToken, CancellationToken cancellationToken);

    /// <summary>Deleting an object that is already gone is a success.</summary>
    Task<Result> DeleteAsync(string key, CancellationToken cancellationToken);
}
