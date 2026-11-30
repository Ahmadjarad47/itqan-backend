using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

internal static class PurchaseLoader
{
    /// <summary>The request with its stages, contacts and quotes; tracked when <paramref name="forChange"/> is true.</summary>
    public static Task<PurchaseRequest?> LoadAsync(IApplicationDbContext db, Guid id, bool forChange, CancellationToken cancellationToken)
    {
        var requests = forChange ? db.PurchaseRequests : db.PurchaseRequests.AsNoTracking();
        return requests
            .Include(p => p.Stages)
            .Include(p => p.Contacts)
            .Include(p => p.Quotes)
            .Include(p => p.Awards)
            .Include(p => p.EtaRevisions)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
