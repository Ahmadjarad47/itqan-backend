using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Common;

/// <summary>
/// A folder of a component's files; <paramref name="Version"/> is its ETag. <paramref name="FolderCount"/> and <paramref name="FileCount"/>
/// count its direct children only (the counts are 0 on the answer to a create, rename or move).
/// </summary>
public sealed record FolderResponse(
    Guid Id,
    AttachmentOwnerType OwnerType,
    Guid OwnerId,
    Guid? ParentId,
    string Name,
    int FolderCount,
    int FileCount,
    uint Version);
