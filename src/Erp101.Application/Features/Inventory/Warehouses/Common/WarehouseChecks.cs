using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Warehouses.Common;

internal static class WarehouseChecks
{
    /// <summary>W1 (code), W2 (parent exists and is not the warehouse itself or below it) and the manager exists.</summary>
    public static async Task<Result> CanSaveAsync(
        IApplicationDbContext db, string code, Guid? parentId, Guid? managerId, Guid? selfId, CancellationToken cancellationToken)
    {
        if (await db.Warehouses.AnyAsync(w => w.Code == code && w.Id != selfId, cancellationToken))
        {
            return WarehouseErrors.CodeTaken;
        }

        if (managerId is { } manager && !await db.Employees.AnyAsync(e => e.Id == manager, cancellationToken))
        {
            return WarehouseErrors.ManagerNotFound;
        }

        if (parentId is not { } parent)
        {
            return Result.Success();
        }

        var parents = await db.Warehouses.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.ParentId, cancellationToken);
        if (!parents.ContainsKey(parent))
        {
            return WarehouseErrors.ParentNotFound;
        }

        // Walk up from the new parent: meeting the warehouse itself means it would sit below its own subtree.
        var seen = new HashSet<Guid>();
        for (Guid? current = parent; current is { } id && seen.Add(id); current = parents.GetValueOrDefault(id))
        {
            if (id == selfId)
            {
                return WarehouseErrors.CircularParent;
            }
        }

        // Only a new place in the tree is measured, so an older, deeper hierarchy can still be edited.
        if (selfId is { } self && parents.GetValueOrDefault(self) == parent)
        {
            return Result.Success();
        }

        var above = 0;
        var walked = new HashSet<Guid>();
        for (Guid? current = parent; current is { } id && walked.Add(id); current = parents.GetValueOrDefault(id))
        {
            above++;
        }

        return above + HeightOf(parents, selfId) <= Warehouse.MaxDepth ? Result.Success() : WarehouseErrors.TooDeep;
    }

    /// <summary>Levels of the subtree that moves: 1 for a new or childless warehouse.</summary>
    private static int HeightOf(Dictionary<Guid, Guid?> parents, Guid? rootId)
    {
        if (rootId is not { } root)
        {
            return 1;
        }

        var children = parents.ToLookup(p => p.Value, p => p.Key);
        var seen = new HashSet<Guid> { root };
        var level = new List<Guid> { root };
        var height = 0;
        while (level.Count > 0)
        {
            height++;
            level = level.SelectMany(id => children[id]).Where(seen.Add).ToList();
        }

        return height;
    }
}
