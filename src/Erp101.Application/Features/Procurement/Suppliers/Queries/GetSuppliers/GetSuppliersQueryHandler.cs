using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

internal sealed class GetSuppliersQueryHandler(IApplicationDbContext db, IVersionedCache cache)
    : IQueryHandler<GetSuppliersQuery, IReadOnlyList<SupplierListItem>>
{
    private static readonly TimeSpan CountsLifetime = TimeSpan.FromMinutes(5);

    public async ValueTask<Result<IReadOnlyList<SupplierListItem>>> Handle(GetSuppliersQuery query, CancellationToken cancellationToken)
    {
        var suppliers = db.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            suppliers = suppliers.Where(s =>
                s.Name.Contains(term) || s.Category.Contains(term) || s.ContactPerson.Contains(term) || s.City.Contains(term));
        }

        var rows = await suppliers.OrderBy(s => s.Name).ToListAsync(cancellationToken);
        // Counting reads every request, contact and quote; the result only changes when one of those does.
        var requests = await cache.GetOrCreateAsync(
            CacheAreas.Purchases, "supplier-request-counts", CountsLifetime, RequestCountsAsync, cancellationToken);

        return rows
            .Select(s => new SupplierListItem(
                s.Id,
                s.Name,
                s.Category,
                s.Rating,
                s.ContactPerson,
                s.Phone,
                s.Email,
                s.City,
                requests.GetValueOrDefault(s.Id),
                s.CustomFields))
            .ToList();
    }

    /// <summary>
    /// Per supplier, the purchase requests that use it as the chosen supplier, a contact or a quote, each counted once.
    /// One grouped pass over the three sources: counting per supplier instead scans the requests once for every supplier.
    /// </summary>
    private async Task<Dictionary<Guid, int>> RequestCountsAsync(CancellationToken cancellationToken)
    {
        var chosen = db.PurchaseRequests.Where(p => p.SupplierId != null)
            .Select(p => new { SupplierId = p.SupplierId!.Value, RequestId = p.Id });
        var contacted = db.PurchaseRequests.SelectMany(p => p.Contacts, (p, c) => new { c.SupplierId, RequestId = p.Id });
        var quoted = db.PurchaseRequests.SelectMany(p => p.Quotes, (p, q) => new { q.SupplierId, RequestId = p.Id });

        return await chosen.Union(contacted).Union(quoted) // Union removes a request that uses a supplier in two ways
            .GroupBy(link => link.SupplierId)
            .Select(group => new { SupplierId = group.Key, Requests = group.Count() })
            .ToDictionaryAsync(x => x.SupplierId, x => x.Requests, cancellationToken);
    }
}
