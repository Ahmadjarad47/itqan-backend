namespace Erp101.Infrastructure.Storage;

/// <summary>Settings of the object store (section <c>Storage</c>): a MinIO or any S3 compatible endpoint.</summary>
public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>For example <c>http://minio:9000</c>. Empty means no store is configured: file operations answer 503.</summary>
    public string Endpoint { get; set; } = string.Empty;

    public string AccessKey { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    public string Bucket { get; set; } = "erp101";

    public string Region { get; set; } = "us-east-1";

    public bool IsConfigured => Endpoint.Length > 0 && AccessKey.Length > 0 && SecretKey.Length > 0;
}
