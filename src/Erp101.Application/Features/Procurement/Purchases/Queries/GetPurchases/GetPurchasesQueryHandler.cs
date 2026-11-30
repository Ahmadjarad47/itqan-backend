using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

internal sealed class GetPurchasesQueryHandler(IApplicationDbContext db, TimeProvider time) : IQueryHandler<GetPurchasesQuery, PagedList<PurchaseListItem>>
{
    public async ValueTask<Result<PagedList<PurchaseListItem>>> Handle(GetPurchasesQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var requests = PurchaseFilter.Apply(db.PurchaseRequests.AsNoTracking(), query, today);

        var total = await requests.CountAsync(cancellationToken);
        var page = await requests
            .Include(p => p.Stages)
            .Include(p => p.Contacts)
            .Include(p => p.Awards)
            .OrderByDescending(p => p.Number)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var supplierIds = page.Where(p => p.SupplierId != null).Select(p => p.SupplierId!.Value).Distinct().ToList();
        var projectIds = page.Where(p => p.ProjectId != null).Select(p => p.ProjectId!.Value).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking().Where(s => supplierIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var projects = await db.Projects.AsNoTracking().Where(p => projectIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Code, cancellationToken);

        var nodeIds = page.Where(p => p.NodeId != null).Select(p => p.NodeId!.Value).Distinct().ToList();
        var nodes = await db.BomNodes.AsNoTracking().Where(n => nodeIds.Contains(n.Id)).ToDictionaryAsync(n => n.Id, n => n.Code, cancellationToken);

        var items = page.Select(p => new PurchaseListItem(
            p.Id, p.Number, p.Title, p.Kind, p.ProjectId, p.ProjectId is { } pid ? projects.GetValueOrDefault(pid) : null, p.NodeId, p.MaterialId, p.WarehouseId,
            p.Quantity, p.Unit, p.Priority, p.SupplierId, p.SupplierId is { } sid ? suppliers.GetValueOrDefault(sid) : null, p.UnitPrice, p.Eta,
            p.CurrentStageIndex >= PurchaseRequest.StageCount ? null : (PurchaseStageKey)p.CurrentStageIndex,
            p.Stages.Count(s => s.Done), p.Progress, PurchaseLabels.Status(p), p.IsCompleted, p.IsDelayedOn(today), p.EtaDelayDays(today),
            p.Contacts.Count(c => c.IsOverdueOn(today)), p.CreatedAt,
            p.NodeId is { } nid ? nodes.GetValueOrDefault(nid) : null,
            [.. p.Stages.OrderBy(s => s.Position).Select(s => s.Done)],
            p.ResearchDays(today),
            p.QualityResult,
            p.Awards.Count)).ToList();

        return new PagedList<PurchaseListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
