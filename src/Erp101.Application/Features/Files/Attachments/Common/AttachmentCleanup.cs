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

    /// <summary>Spec 11, T24: the files of contacts, quotes or awards removed from a purchase request.</summary>
    public static async Task RemoveForSubAsync(IApplicationDbContext db, Guid purchaseId, IReadOnlyCollection<Guid> subIds, CancellationToken cancellationToken)
    {
        if (subIds.Count == 0)
        {
            return;
        }

        var attachments = await db.Attachments
            .Where(a => a.OwnerType == AttachmentOwnerType.Purchase && a.OwnerId == purchaseId && a.SubId != null && subIds.Contains(a.SubId.Value))
            .ToListAsync(cancellationToken);
        db.Attachments.RemoveRange(attachments);
    }
}
