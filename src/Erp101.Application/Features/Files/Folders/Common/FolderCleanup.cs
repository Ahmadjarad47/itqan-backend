using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Folders.Common;

/// <summary>
/// D7: deleting components or projects removes their folders. Call it after <c>AttachmentCleanup.RemoveForAsync</c> (the files go first).
/// The caller saves.
/// </summary>
internal static class FolderCleanup
{
    public static async Task RemoveForAsync(IApplicationDbContext db, AttachmentOwnerType ownerType, IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken)
    {
        if (ownerIds.Count == 0)
        {
            return;
        }

        var folders = await db.Folders.Where(f => f.OwnerType == ownerType && ownerIds.Contains(f.OwnerId)).ToListAsync(cancellationToken);
        db.Folders.RemoveRange(folders);
    }
}
