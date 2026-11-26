using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

internal sealed class GetStockMovementsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetStockMovementsQuery, PagedList<StockMovementListItem>>
{
    public async ValueTask<Result<PagedList<StockMovementListItem>>> Handle(GetStockMovementsQuery query, CancellationToken cancellationToken)
    {
        var movements = db.StockMovements.AsNoTracking()
            .Where(m => (query.MaterialId == null || m.MaterialId == query.MaterialId)
                        && (query.WarehouseId == null || m.WarehouseId == query.WarehouseId)
                        && (query.Type == null || m.Type == query.Type)
                        && (query.From == null || m.Date >= query.From)
                        && (query.To == null || m.Date <= query.To));

        var total = await movements.CountAsync(cancellationToken);
        var items = await (
                from m in movements
                join material in db.Materials on m.MaterialId equals material.Id
                join w in db.Warehouses on m.WarehouseId equals w.Id
                orderby m.Date descending, m.At descending
                select new StockMovementListItem(
                    m.Id,
                    m.MaterialId,
                    material.Code,
                    material.Name,
                    m.Type,
                    m.Quantity,
                    m.Date,
                    m.At,
                    m.WarehouseId,
                    w.Name,
                    m.ShelfId,
                    w.Shelves.Where(s => s.Id == m.ShelfId).Select(s => s.Code).FirstOrDefault(),
                    m.UnitCost,
                    m.SellPrice,
                    m.Source,
                    m.DocumentNo,
                    m.Reference,
                    m.ExpiryDate,
                    m.TransferId,
                    m.RequisitionId,
                    m.OperationId,
                    m.SupplierId,
                    m.PurchaseId,
                    m.CreatedBy))
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        return new PagedList<StockMovementListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
