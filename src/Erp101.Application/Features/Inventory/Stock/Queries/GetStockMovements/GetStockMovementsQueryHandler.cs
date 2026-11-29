using System.Globalization;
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
        var movements = db.StockMovements.AsNoTracking()
            .Where(m => (query.MaterialId == null || m.MaterialId == query.MaterialId)
                        && (query.WarehouseId == null || m.WarehouseId == query.WarehouseId)
                        && (query.Type == null || m.Type == query.Type)
                        && (query.From == null || m.Date >= query.From)
                        && (query.To == null || m.Date <= query.To)
                        && (query.Source == null || m.Source == query.Source)
                        && (query.SupplierId == null || m.SupplierId == query.SupplierId));
        if (query.Direction is { } direction)
        {
            movements = direction == MovementDirection.In ? movements.Where(m => m.Quantity > 0) : movements.Where(m => m.Quantity < 0);
        }

        var term = query.Search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            movements = movements.Where(m => m.DocumentNo.Contains(term) || m.Reference.Contains(term)
                                             || db.Materials.Any(c => c.Id == m.MaterialId && (c.Code.Contains(term) || c.Name.Contains(term))));
        }

        // Counting a ledger of millions of rows costs far more than reading one page of it, and the count only changes with
        // the inventory, so it is shared until then.
        var filter = string.Create(
            CultureInfo.InvariantCulture,
            $"movements-total:{query.MaterialId}:{query.WarehouseId}:{query.Type}:{query.From:yyyy-MM-dd}:{query.To:yyyy-MM-dd}:{query.Direction}:{query.Source}:{query.SupplierId}:{term}");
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
