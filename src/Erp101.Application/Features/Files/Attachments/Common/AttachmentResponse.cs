using Erp101.Domain.Files;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Files.Attachments.Common;

/// <summary>The metadata of a file; <paramref name="Version"/> is its ETag. The bytes come from <c>GET /files/{id}/content</c>.</summary>
public sealed record AttachmentResponse(
    Guid Id,
    AttachmentOwnerType OwnerType,
    Guid OwnerId,
    PurchaseStageKey? SubKey,
    AttachmentKind Kind,
    string FileName,
    string ContentType,
    long Size,
    Guid? UploadedBy,
    string? UploadedByName,
    DateTimeOffset UploadedAt,
    uint Version,
    Guid? SubId,
    Guid? FolderId,
    PreviewStatus PreviewStatus);
