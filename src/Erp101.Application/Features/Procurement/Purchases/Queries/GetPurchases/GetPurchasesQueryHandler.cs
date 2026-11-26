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
        var requests = db.PurchaseRequests.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            requests = requests.Where(p => p.Number.Contains(term) || p.Title.Contains(term));
        }

        if (query.Kind is { } kind)
        {
            requests = kind switch
            {
                PurchaseKind.Component => requests.Where(p => p.NodeId != null),
                PurchaseKind.Supply => requests.Where(p => p.NodeId == null && p.MaterialId != null),
                _ => requests.Where(p => p.NodeId == null && p.MaterialId == null),
            };
        }

        if (query.ProjectId is { } projectId)
        {
            requests = requests.Where(p => p.ProjectId == projectId);
        }

        if (query.SupplierId is { } supplierId)
        {
            requests = requests.Where(p => p.SupplierId == supplierId);
        }

        if (query.Priority is { } priority)
        {
            requests = requests.Where(p => p.Priority == priority);
        }

        if (query.Stage is { } stage)
        {
            // The first open stage: this one is open and the one before it (if any) is done.
            var position = (int)stage + 1;
            requests = requests.Where(p =>
                p.Stages.Any(s => s.Key == stage && !s.Done) && (position == 1 || p.Stages.Any(s => s.Position == position - 1 && s.Done)));
        }

        if (query.State is { } state)
        {
            requests = state switch
            {
                PurchaseState.Open => requests.Where(p => !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
                PurchaseState.Completed => requests.Where(p => p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
                PurchaseState.Incoming => requests.Where(p =>
                    p.Stages.Any(s => s.Key == PurchaseStageKey.PoCreated && s.Done) && !p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done)),
                PurchaseState.AwaitingQuotes => requests.Where(p =>
                    p.Stages.Any(s => s.Key == PurchaseStageKey.RfqSent && s.Done) && !p.Stages.Any(s => s.Key == PurchaseStageKey.OptionsPresented && s.Done)),
                PurchaseState.AwaitingReceipt => requests.Where(p =>
                    p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done) && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done)),
                _ => requests.Where(p => p.Eta != null && p.Eta < today && !p.Stages.Any(s => s.Key == PurchaseStageKey.Delivered && s.Done)),
            };
        }

        var total = await requests.CountAsync(cancellationToken);
        var page = await requests
            .Include(p => p.Stages)
            .Include(p => p.Contacts)
            .OrderByDescending(p => p.Number)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var supplierIds = page.Where(p => p.SupplierId != null).Select(p => p.SupplierId!.Value).Distinct().ToList();
        var projectIds = page.Where(p => p.ProjectId != null).Select(p => p.ProjectId!.Value).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking().Where(s => supplierIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var projects = await db.Projects.AsNoTracking().Where(p => projectIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Code, cancellationToken);

        var items = page.Select(p => new PurchaseListItem(
            p.Id, p.Number, p.Title, p.Kind, p.ProjectId, p.ProjectId is { } pid ? projects.GetValueOrDefault(pid) : null, p.NodeId, p.MaterialId, p.WarehouseId,
            p.Quantity, p.Unit, p.Priority, p.SupplierId, p.SupplierId is { } sid ? suppliers.GetValueOrDefault(sid) : null, p.UnitPrice, p.Eta,
            p.CurrentStageIndex >= PurchaseRequest.StageCount ? null : (PurchaseStageKey)p.CurrentStageIndex,
            p.Stages.Count(s => s.Done), p.Progress, PurchaseLabels.Status(p), p.IsCompleted, p.IsDelayedOn(today), p.EtaDelayDays(today),
            p.Contacts.Count(c => c.IsOverdueOn(today)), p.CreatedAt)).ToList();

        return new PagedList<PurchaseListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
