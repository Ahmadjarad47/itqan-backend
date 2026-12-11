using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

internal sealed class GetSupplyRequestsQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IVersionedCache cache, TimeProvider time)
    : IQueryHandler<GetSupplyRequestsQuery, SupplyRequestPage>
{
    private static readonly TimeSpan CountsLifetime = TimeSpan.FromMinutes(1);

    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<SupplyRequestPage>> Handle(GetSupplyRequestsQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<SupplyRequestPage>> RunAsync(GetSupplyRequestsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var all = db.PurchaseRequests.AsNoTracking().Where(p => p.NodeId == null && p.MaterialId != null);

        var requests = all.In(query.Segment, today);
        if (query.MaterialId is { } materialId)
        {
            requests = requests.Where(p => p.MaterialId == materialId);
        }

        if (query.WarehouseId is { } warehouseId)
        {
            var parents = await db.Warehouses.AsNoTracking().Select(w => new { w.Id, w.ParentId }).ToListAsync(cancellationToken);
            var subtree = new WarehouseTree(parents.Select(w => (w.Id, w.ParentId))).Subtree(warehouseId).ToList();
            requests = requests.Where(p => p.WarehouseId != null && subtree.Contains(p.WarehouseId.Value));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            requests = requests.Where(p => p.Number.Contains(term) || p.Title.Contains(term)
                                           || db.Materials.Any(m => m.Id == p.MaterialId && (m.Code.Contains(term) || m.Name.Contains(term))));
        }

        var total = await requests.CountAsync(cancellationToken);
        var page = await Sorted(requests, query.Sort)
            .Include(p => p.Stages)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var materialIds = page.Select(p => p.MaterialId!.Value).Distinct().ToList();
        var warehouseIds = page.Where(p => p.WarehouseId != null).Select(p => p.WarehouseId!.Value).Distinct().ToList();
        var supplierIds = page.Where(p => p.SupplierId != null).Select(p => p.SupplierId!.Value).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking().Where(m => materialIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Code, m.Name })
            .ToDictionaryAsync(m => m.Id, cancellationToken);
        var warehouses = await db.Warehouses.AsNoTracking().Where(w => warehouseIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, w => w.Name, cancellationToken);
        var suppliers = await db.Suppliers.AsNoTracking().Where(s => supplierIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        var rows = page.Select(p =>
        {
            var material = materials.GetValueOrDefault(p.MaterialId!.Value);
            return new SupplyRequestRow(
                p.Id, p.Number, p.Title, p.MaterialId!.Value, material?.Code, material?.Name,
                p.WarehouseId, p.WarehouseId is { } wid ? warehouses.GetValueOrDefault(wid) : null,
                p.Quantity, p.Unit, p.Priority, p.SupplierId, p.SupplierId is { } sid ? suppliers.GetValueOrDefault(sid) : null,
                p.UnitPrice, p.Eta, p.QualityResult, p.Stages.OrderBy(s => s.Position).Select(s => s.Done).ToList(),
                p.EtaDelayDays(today), p.CreatedAt);
        }).ToList();

        // "Late" depends on the day, so the day is part of the key.
        var counts = await cache.GetOrCreateAsync(
            CacheAreas.Purchases,
            $"supply-counts:{today:yyyy-MM-dd}",
            CountsLifetime,
            token => CountAsync(all, today, token),
            cancellationToken);

        return new SupplyRequestPage(rows, Math.Max(query.Page.Page, 1), query.Page.Take, total, counts);
    }

    private static IQueryable<PurchaseRequest> Sorted(IQueryable<PurchaseRequest> requests, SupplyRequestSort sort) => sort switch
    {
        SupplyRequestSort.Eta => requests.OrderBy(p => p.Eta == null).ThenBy(p => p.Eta).ThenByDescending(p => p.Number),
        SupplyRequestSort.Priority => requests
            .OrderBy(p => p.Priority == PurchasePriority.Urgent ? 0 : p.Priority == PurchasePriority.High ? 1 : 2)
            .ThenByDescending(p => p.Number),
        // Stages are completed in order, so the number done is how far the request is.
        SupplyRequestSort.Stage => requests.OrderByDescending(p => p.Stages.Count(s => s.Done)).ThenByDescending(p => p.Number),
        _ => requests.OrderByDescending(p => p.Number),
    };

    private static async Task<SupplyRequestCounts> CountAsync(IQueryable<PurchaseRequest> all, DateOnly today, CancellationToken cancellationToken)
    {
        Task<int> Count(SupplySegment segment) => all.In(segment, today).CountAsync(cancellationToken);

        // One after another: a database context runs one query at a time.
        var every = await Count(SupplySegment.All);
        var open = await Count(SupplySegment.Open);
        var awaiting = await Count(SupplySegment.Awaiting);
        var late = await Count(SupplySegment.Late);
        var rejected = await Count(SupplySegment.Rejected);
        var received = await Count(SupplySegment.Received);
        var pendingValue = await all.In(SupplySegment.Pending, today)
            .SelectMany(p => p.Awards, (p, a) => new { p, a })
            .SelectMany(x => x.p.Quotes.Where(q => q.Id == x.a.QuoteId), (x, q) => x.a.Quantity * q.UnitPrice)
            .SumAsync(cancellationToken);

        return new SupplyRequestCounts(every, open, awaiting, late, rejected, received, every - received, pendingValue);
    }
}
