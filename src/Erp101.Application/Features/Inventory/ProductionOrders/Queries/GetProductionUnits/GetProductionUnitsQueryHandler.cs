using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionUnits;

internal sealed class GetProductionUnitsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProductionUnitsQuery, PagedList<ProductionUnitItem>>
{
    public async ValueTask<Result<PagedList<ProductionUnitItem>>> Handle(GetProductionUnitsQuery query, CancellationToken cancellationToken)
    {
        var units = db.ProjectModels.AsNoTracking()
            .SelectMany(m => m.Units, (m, u) => new { Model = m, Unit = u });
        if (query.State is { } state)
        {
            units = units.Where(x => x.Unit.Status == state);
        }

        if (query.ProjectId is { } projectId)
        {
            units = units.Where(x => x.Model.ProjectId == projectId);
        }

        var total = await units.CountAsync(cancellationToken);
        var rows = await units
            .Join(db.Projects, x => x.Model.ProjectId, p => p.Id, (x, p) => new { x.Model, x.Unit, ProjectCode = p.Code })
            .GroupJoin(db.ProductionOrders, x => x.Unit.ProductionOrderId, o => o.Id, (x, o) => new { x.Model, x.Unit, x.ProjectCode, Orders = o })
            .SelectMany(x => x.Orders.DefaultIfEmpty(), (x, o) => new { x.Model, x.Unit, x.ProjectCode, OrderNumber = o == null ? null : o.Number })
            .OrderByDescending(x => x.Unit.CreatedAt)
            .ThenByDescending(x => x.Unit.Number)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .Select(x => new ProductionUnitItem(
                x.Unit.Id,
                x.Unit.Serial,
                x.Unit.Number,
                x.Unit.Status,
                x.Model.ProjectId,
                x.ProjectCode,
                x.Model.Id,
                x.Model.Code,
                x.Model.Name,
                x.Unit.ProductionOrderId,
                x.OrderNumber))
            .ToListAsync(cancellationToken);
        return new PagedList<ProductionUnitItem>(rows, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
