using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Common;

/// <summary>
/// A4: deleting components, projects, product cards, purchase requests or tasks removes their attachment rows; the stored objects are deleted
/// after the save commits (see <c>AttachmentObjectsInterceptor</c>). The caller saves.
/// </summary>
internal static class AttachmentCleanup
{
    public static async Task RemoveForAsync(IApplicationDbContext db, AttachmentOwnerType ownerType, IReadOnlyCollection<Guid> ownerIds, CancellationToken cancellationToken)
    {
        if (ownerIds.Count == 0)
        {
            return;
        }

        var attachments = await db.Attachments.Where(a => a.OwnerType == ownerType && ownerIds.Contains(a.OwnerId)).ToListAsync(cancellationToken);
        db.Attachments.RemoveRange(attachments);
    }
}
