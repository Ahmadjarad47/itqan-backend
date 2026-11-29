namespace Erp101.Api.Infrastructure;

/// <summary>The body limit of the two upload endpoints: Files:MaxBytes plus room for the multipart envelope.</summary>
public sealed record UploadLimit(long MaxBytes);
