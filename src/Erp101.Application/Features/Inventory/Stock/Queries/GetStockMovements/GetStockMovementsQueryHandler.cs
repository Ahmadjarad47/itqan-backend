using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

internal sealed class GetStockMovementsQueryHandler(IApplicationDbContext db, IVersionedCache cache)
    : IQueryHandler<GetStockMovementsQuery, PagedList<StockMovementListItem>>
{
    private static readonly TimeSpan TotalLifetime = TimeSpan.FromMinutes(1);

    public async ValueTask<Result<PagedList<StockMovementListItem>>> Handle(GetStockMovementsQuery query, CancellationToken cancellationToken)
    {
        var movements = await query.Filter.ApplyAsync(db, cancellationToken);

        // Counting a ledger of millions of rows costs far more than reading one page of it, and the count only changes with
        // the inventory, so it is shared until then.
        var filter = $"movements-total:{query.Filter.CacheKey}";
        var total = await cache.GetOrCreateAsync(CacheAreas.Inventory, filter, TotalLifetime, movements.CountAsync, cancellationToken);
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
                    material.Unit,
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
