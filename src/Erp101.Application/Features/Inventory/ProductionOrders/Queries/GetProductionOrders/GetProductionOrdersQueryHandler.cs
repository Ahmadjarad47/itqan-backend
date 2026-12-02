using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrders;

internal sealed class GetProductionOrdersQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetProductionOrdersQuery, PagedList<ProductionOrderListItem>>
{
    public async ValueTask<Result<PagedList<ProductionOrderListItem>>> Handle(GetProductionOrdersQuery query, CancellationToken cancellationToken)
    {
        var orders = db.ProductionOrders.AsNoTracking().AsQueryable();
        if (query.ProjectId is { } projectId)
        {
            orders = orders.Where(o => o.ProjectId == projectId);
        }

        if (query.Status is { } status)
        {
            orders = orders.Where(o => o.Status == status);
        }

        var rows = orders
            .Join(db.Projects, o => o.ProjectId, p => p.Id, (o, p) => new { Order = o, ProjectCode = p.Code })
            .Join(db.ProjectModels, x => x.Order.ModelId, m => m.Id, (x, m) => new { x.Order, x.ProjectCode, ModelCode = m.Code });
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(x => x.Order.Number.Contains(term) || x.Order.ContractRef.Contains(term) || x.ProjectCode.Contains(term));
        }

        var total = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderByDescending(x => x.Order.CreatedAt)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .Select(x => new ProductionOrderListItem(
                x.Order.Id,
                x.Order.Number,
                x.Order.ProjectId,
                x.ProjectCode,
                x.Order.ModelId,
                x.ModelCode,
                x.Order.Quantity,
                x.Order.ContractRef,
                x.Order.ContractDate,
                x.Order.Status,
                x.Order.Reservations.Count(r => r.Required > r.Reserved),
                x.Order.CreatedAt,
                x.Order.Version))
            .ToListAsync(cancellationToken);
        return new PagedList<ProductionOrderListItem>(page, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
