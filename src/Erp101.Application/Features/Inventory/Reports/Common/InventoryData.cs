using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Reports.Common;

/// <summary>
/// What the reports read: every card with its stock per place, and the warehouse hierarchy. A factory has hundreds to
/// a few thousand cards, so reports are computed in memory from one read.
/// </summary>
internal sealed record InventoryData(IReadOnlyList<Material> Materials, IReadOnlyDictionary<Guid, Guid?> Parents)
{
    public static async Task<InventoryData> LoadAsync(IApplicationDbContext db, CancellationToken cancellationToken) => new(
        await db.Materials.AsNoTracking().Include(m => m.Locations).ToListAsync(cancellationToken),
        await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.ParentId, cancellationToken));

    /// <summary>The warehouse and all its sub-warehouses; null (no filter) when <paramref name="warehouseId"/> is null.</summary>
    public IReadOnlySet<Guid>? Scope(Guid? warehouseId)
    {
        if (warehouseId is not { } root)
        {
            return null;
        }

        var children = Parents.ToLookup(p => p.Value, p => p.Key);
        var ids = new HashSet<Guid> { root };
        var pending = new Queue<Guid>([root]);
        while (pending.TryDequeue(out var current))
        {
            foreach (var child in children[current])
            {
                if (ids.Add(child))
                {
                    pending.Enqueue(child);
                }
            }
        }

        return ids;
    }

    public static decimal QuantityIn(Material material, IReadOnlySet<Guid>? scope) =>
        scope is null ? material.Stock : material.Locations.Where(l => scope.Contains(l.WarehouseId)).Sum(l => l.Quantity);

    /// <summary>Movements of the scope (all when null), optionally since a date.</summary>
    public static IQueryable<StockMovement> Movements(IApplicationDbContext db, IReadOnlySet<Guid>? scope, DateOnly? since = null)
    {
        var movements = db.StockMovements.AsNoTracking();
        if (scope is not null)
        {
            var ids = scope.ToList();
            movements = movements.Where(m => ids.Contains(m.WarehouseId));
        }

        return since is { } from ? movements.Where(m => m.Date >= from) : movements;
    }
}
