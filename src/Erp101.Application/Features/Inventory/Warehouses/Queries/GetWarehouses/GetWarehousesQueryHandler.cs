using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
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

        var ids = warehouses.Select(w => w.Id).ToHashSet();
        var children = warehouses
            .ToLookup(w => w.ParentId is { } parent && ids.Contains(parent) ? parent : (Guid?)null);
        var rows = new List<WarehouseListItem>();
        Walk(null, 0, string.Empty);
        return rows;

        void Walk(Guid? parentId, int depth, string path)
        {
            foreach (var w in children[parentId].OrderBy(w => w.Code, CodeComparer.Instance))
            {
                var fullPath = path.Length == 0 ? w.Name : $"{path} / {w.Name}";
                var (items, value) = stock.GetValueOrDefault(w.Id);
                rows.Add(new WarehouseListItem(w.Id, w.Code, w.Name, w.ParentId, depth, fullPath, w.ManagerId, w.Shelves.Count, items, Math.Round(value, 2)));
                Walk(w.Id, depth + 1, fullPath);
            }
        }
    }
}
