using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Folders.Common;

internal static class FolderAccess
{
    /// <summary>The folder (tracked) when it exists and the caller may change the files of its component (D8); else the error.</summary>
    public static async Task<Result<Folder>> LoadForEditAsync(
        IApplicationDbContext db, IUserContext user, IAccessService access, Guid folderId, CancellationToken cancellationToken)
    {
        var folder = await db.Folders.SingleOrDefaultAsync(f => f.Id == folderId, cancellationToken);
        if (folder is null)
        {
            return FolderErrors.NotFound;
        }

        var allowed = await AttachmentAccess.RequireAsync(db, user, access, folder.OwnerType, folder.OwnerId, edit: true, cancellationToken);
        return allowed.IsFailure ? allowed.Error : folder;
    }

    /// <summary>D3: a target folder must exist (404) and belong to the same component (400). Null is the top level. <paramref name="tree"/> is that component's tree.</summary>
    public static async Task<Result> CheckTargetAsync(IApplicationDbContext db, FolderTree tree, Guid? folderId, CancellationToken cancellationToken)
    {
        if (folderId is not { } id || tree.Parents.ContainsKey(id))
        {
            return Result.Success();
        }

        return await db.Folders.AnyAsync(f => f.Id == id, cancellationToken) ? FolderErrors.WrongOwner : FolderErrors.NotFound;
    }
}
