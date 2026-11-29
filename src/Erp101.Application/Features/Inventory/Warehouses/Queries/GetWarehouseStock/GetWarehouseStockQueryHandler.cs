using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseStock;

internal sealed class GetWarehouseStockQueryHandler(IApplicationDbContext db) : IQueryHandler<GetWarehouseStockQuery, WarehouseStockPage>
{
    public async ValueTask<Result<WarehouseStockPage>> Handle(GetWarehouseStockQuery query, CancellationToken cancellationToken)
    {
        var parents = await db.Warehouses.AsNoTracking().Select(w => new { w.Id, w.ParentId }).ToListAsync(cancellationToken);
        if (!parents.Exists(w => w.Id == query.WarehouseId))
        {
            return WarehouseErrors.NotFound;
        }

        List<Guid> scope = query.IncludeChildren
            ? [.. new WarehouseTree(parents.Select(w => (w.Id, w.ParentId))).Subtree(query.WarehouseId)]
            : [query.WarehouseId];

        var materials = db.Materials.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            materials = materials.Where(m => m.Code.Contains(term) || m.Name.Contains(term));
        }

        var places = materials
            .SelectMany(m => m.Locations, (material, location) => new { material, location })
            .Where(x => scope.Contains(x.location.WarehouseId));
        if (query.ShelfId is { } shelf)
        {
            places = places.Where(x => x.location.ShelfId == shelf);
        }

        var total = await places.CountAsync(cancellationToken);
        var value = await places.SumAsync(x => x.location.Quantity * x.material.UnitCost, cancellationToken);
        var rows = await places
            .OrderBy(x => x.material.Code)
            .ThenBy(x => x.location.WarehouseId)
            .ThenBy(x => x.location.ShelfId)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .Select(x => new
            {
                x.material.Id,
                x.material.Code,
                x.material.Name,
                x.material.Unit,
                x.material.UnitCost,
                x.material.MinStock,
                x.material.MaxStock,
                Stock = x.material.Locations.Sum(l => l.Quantity),
                x.location.WarehouseId,
                x.location.ShelfId,
                x.location.Quantity,
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new WarehouseStockRow(
                r.Id,
                r.Code,
                r.Name,
                r.Unit,
                r.WarehouseId,
                r.ShelfId,
                r.Quantity,
                r.UnitCost,
                Math.Round(r.Quantity * r.UnitCost, 2),
                StockLevels.Of(r.Stock, r.MinStock, r.MaxStock)))
            .ToList();

        return new WarehouseStockPage(
            Math.Round(value, 2), new PagedList<WarehouseStockRow>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total));
    }
}
