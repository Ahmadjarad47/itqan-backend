using Erp101.Domain.Files;

namespace Erp101.Application.Abstractions.Storage;

/// <summary>The upload limit (<c>Files:MaxBytes</c>, spec 09 A2), set from the configuration.</summary>
public sealed class FileLimits
{
    public long MaxBytes { get; init; } = AttachmentRules.DefaultMaxBytes;
}
