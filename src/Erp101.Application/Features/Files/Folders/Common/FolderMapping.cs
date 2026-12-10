using Erp101.Domain.Files;

namespace Erp101.Application.Features.Files.Folders.Common;

internal static class FolderMapping
{
    public static FolderResponse ToResponse(this Folder f, int folderCount = 0, int fileCount = 0) =>
        new(f.Id, f.OwnerType, f.OwnerId, f.ParentId, f.Name, folderCount, fileCount, f.Version);
}
