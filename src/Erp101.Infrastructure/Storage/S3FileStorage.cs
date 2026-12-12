using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Erp101.Infrastructure.Storage;

/// <summary>
/// <see cref="IFileStorage"/> over the S3 API (SeaweedFS, MinIO, AWS or any compatible store). The bucket is created on first use. Any failure to reach the store, or a store
/// error, becomes <c>File.StorageUnavailable</c> and is logged; the caller's own cancellation is not swallowed.
/// </summary>
public sealed class S3FileStorage(IOptions<StorageOptions> options, ILogger<S3FileStorage> logger) : IFileStorage, IDisposable
{
    private readonly StorageOptions _options = options.Value;
    private readonly SemaphoreSlim _bucketLock = new(1, 1);
    private AmazonS3Client? _client;
    private bool _bucketReady;

    public async Task<Result> PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken) =>
        await RunAsync(async client =>
        {
            await EnsureBucketAsync(client, cancellationToken);
            await client.PutObjectAsync(
                new PutObjectRequest { BucketName = _options.Bucket, Key = key, InputStream = content, ContentType = contentType, AutoCloseStream = false }, cancellationToken);
        });

    public async Task<Result<Stream>> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        Stream? stream = null;
        var result = await RunAsync(async client =>
        {
            await EnsureBucketAsync(client, cancellationToken);
            var response = await client.GetObjectAsync(_options.Bucket, key, cancellationToken);
            stream = response.ResponseStream;
        });
        return result.IsFailure ? result.Error : stream!;
    }

    public async Task<Result> CopyAsync(string sourceKey, string targetKey, CancellationToken cancellationToken) =>
        await RunAsync(async client =>
        {
            await EnsureBucketAsync(client, cancellationToken);
            await client.CopyObjectAsync(
                new CopyObjectRequest { SourceBucket = _options.Bucket, SourceKey = sourceKey, DestinationBucket = _options.Bucket, DestinationKey = targetKey },
                cancellationToken);
        });

    public async Task<Result<StoredObjectPage>> ListKeysAsync(string? continuationToken, CancellationToken cancellationToken)
    {
        StoredObjectPage? page = null;
        var result = await RunAsync(async client =>
        {
            await EnsureBucketAsync(client, cancellationToken);
            var response = await client.ListObjectsV2Async(
                new ListObjectsV2Request { BucketName = _options.Bucket, ContinuationToken = continuationToken, MaxKeys = 1000 }, cancellationToken);
            var items = (response.S3Objects ?? []).Select(o => new StoredObject(o.Key, o.Size ?? 0)).ToList();
            page = new StoredObjectPage(items, response.IsTruncated == true ? response.NextContinuationToken : null);
        });
        return result.IsFailure ? result.Error : page!;
    }

    public async Task<Result> DeleteAsync(string key, CancellationToken cancellationToken) =>
        await RunAsync(async client =>
        {
            await EnsureBucketAsync(client, cancellationToken);
            await client.DeleteObjectAsync(_options.Bucket, key, cancellationToken);
        });

    public void Dispose()
    {
        _client?.Dispose();
        _bucketLock.Dispose();
    }

    private async Task<Result> RunAsync(Func<AmazonS3Client, Task> action)
    {
        if (!_options.IsConfigured)
        {
            return FileErrors.StorageUnavailable;
        }

        try
        {
            await action(Client());
            return Result.Success();
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return FileErrors.NotFound;
        }
        catch (Exception ex) when (ex is AmazonServiceException or AmazonClientException or HttpRequestException or IOException)
        {
            logger.LogError(ex, "Object storage call failed");
            return FileErrors.StorageUnavailable;
        }
    }

    private AmazonS3Client Client() => _client ??= new AmazonS3Client(
        new BasicAWSCredentials(_options.AccessKey, _options.SecretKey),
        new AmazonS3Config
        {
            ServiceURL = _options.Endpoint,
            ForcePathStyle = true,
            AuthenticationRegion = _options.Region,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            MaxErrorRetry = 1,
        });

    private async Task EnsureBucketAsync(AmazonS3Client client, CancellationToken cancellationToken)
    {
        if (_bucketReady)
        {
            return;
        }

        await _bucketLock.WaitAsync(cancellationToken);
        try
        {
            if (!_bucketReady)
            {
                var buckets = await client.ListBucketsAsync(cancellationToken);
                if (buckets.Buckets?.Any(b => b.BucketName == _options.Bucket) != true)
                {
                    await client.PutBucketAsync(new PutBucketRequest { BucketName = _options.Bucket }, cancellationToken);
                }

                _bucketReady = true;
            }
        }
        finally
        {
            _bucketLock.Release();
        }
    }
}
