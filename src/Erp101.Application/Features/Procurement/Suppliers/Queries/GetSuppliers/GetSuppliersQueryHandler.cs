using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

internal sealed class GetSuppliersQueryHandler(IApplicationDbContext db, IVersionedCache cache)
    : IQueryHandler<GetSuppliersQuery, PagedList<SupplierListItem>>
{
    private static readonly TimeSpan CountsLifetime = TimeSpan.FromMinutes(5);

    public async ValueTask<Result<PagedList<SupplierListItem>>> Handle(GetSuppliersQuery query, CancellationToken cancellationToken)
    {
        var suppliers = db.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            suppliers = suppliers.Where(s =>
                s.Name.Contains(term) || s.Category.Contains(term) || s.ContactPerson.Contains(term) || s.City.Contains(term));
        }

        if (query.Ids is { Count: > 0 } ids)
        {
            suppliers = suppliers.Where(s => ids.Contains(s.Id));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim();
            suppliers = suppliers.Where(s => s.Category == category);
        }

        var total = await suppliers.CountAsync(cancellationToken);
        var rows = await Sorted(suppliers, query.Sort).Skip(query.Page.Skip).Take(query.Page.Take).ToListAsync(cancellationToken);
        // Counting reads every request, contact and quote; the result only changes when one of those does.
        var requests = await cache.GetOrCreateAsync(
            CacheAreas.Purchases, "supplier-request-counts", CountsLifetime, RequestCountsAsync, cancellationToken);

        var shown = rows.Select(s => s.Id).ToList();
        var awarded = await db.PurchaseRequests.AsNoTracking()
            .Where(p => p.SupplierId != null && shown.Contains(p.SupplierId.Value))
            .GroupBy(p => p.SupplierId!.Value)
            .Select(g => new { SupplierId = g.Key, Requests = g.Count() })
            .ToDictionaryAsync(x => x.SupplierId, x => x.Requests, cancellationToken);

        var items = rows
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
                s.CustomFields,
                s.Version,
                awarded.GetValueOrDefault(s.Id)))
            .ToList();
        return new PagedList<SupplierListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }

    /// <summary>The name is unique, so it settles ties and the order of a page never changes between two requests.</summary>
    private static IQueryable<Supplier> Sorted(IQueryable<Supplier> suppliers, string? sort) => sort switch
    {
        "-name" => suppliers.OrderByDescending(s => s.Name),
        "rating" => suppliers.OrderBy(s => s.Rating).ThenBy(s => s.Name),
        "-rating" => suppliers.OrderByDescending(s => s.Rating).ThenBy(s => s.Name),
        "city" => suppliers.OrderBy(s => s.City).ThenBy(s => s.Name),
        "-city" => suppliers.OrderByDescending(s => s.City).ThenBy(s => s.Name),
        "category" => suppliers.OrderBy(s => s.Category).ThenBy(s => s.Name),
        "-category" => suppliers.OrderByDescending(s => s.Category).ThenBy(s => s.Name),
        _ => suppliers.OrderBy(s => s.Name),
    };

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
