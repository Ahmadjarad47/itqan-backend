using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouses;

internal sealed class GetWarehousesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetWarehousesQuery, IReadOnlyList<WarehouseListItem>>
{
    public async ValueTask<Result<IReadOnlyList<WarehouseListItem>>> Handle(GetWarehousesQuery query, CancellationToken cancellationToken)
    {
        var warehouses = await db.Warehouses.AsNoTracking().Include(w => w.Shelves).ToListAsync(cancellationToken);
        var stock = (await db.Materials.AsNoTracking()
                .SelectMany(m => m.Locations.Where(l => l.Quantity > 0).Select(l => new { l.WarehouseId, l.MaterialId, Value = l.Quantity * m.UnitCost }))
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.WarehouseId)
            .ToDictionary(g => g.Key, g => (Items: g.Select(x => x.MaterialId).Distinct().Count(), Value: g.Sum(x => x.Value)));

        return WarehouseOrder.DepthFirst(warehouses)
            .Select(row =>
            {
                var (items, value) = stock.GetValueOrDefault(row.Warehouse.Id);
                var w = row.Warehouse;
                return new WarehouseListItem(w.Id, w.Code, w.Name, w.ParentId, row.Depth, row.Path, w.ManagerId, w.Shelves.Count, items, Math.Round(value, 2));
            })
            .ToList();
    }
}
