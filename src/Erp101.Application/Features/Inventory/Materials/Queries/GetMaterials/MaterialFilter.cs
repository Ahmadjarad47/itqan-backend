using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

/// <summary>
/// The filtering and ordering of the card list, shared by the list and by <c>view=full</c>. The stock level depends on summed locations,
/// so the filtered cards are read with their locations and paged in memory (a factory has hundreds to a few thousand cards).
/// </summary>
internal static class MaterialFilter
{
    /// <summary>The cards matching the filters (with their locations), ordered by code. <c>Scope</c> is the filtered warehouse and its sub-warehouses.</summary>
    public static async Task<(List<Material> Rows, HashSet<Guid>? Scope)> LoadAsync(
        IApplicationDbContext db, GetMaterialsQuery query, CancellationToken cancellationToken)
    {
        var materials = db.Materials.AsNoTracking().Include(m => m.Locations).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            materials = materials.Where(m => m.Code.Contains(term) || m.Name.Contains(term));
        }

        if (query.Kind is { } kind)
        {
            materials = materials.Where(m => m.Kind == kind);
        }

        if (query.CategoryId is { } category)
        {
            materials = materials.Where(m => m.CategoryId == category);
        }

        HashSet<Guid>? scope = null;
        if (query.WarehouseId is { } warehouseId)
        {
            scope = await SubtreeAsync(db, warehouseId, cancellationToken);
            var ids = scope.ToList();
            materials = materials.Where(m => m.Locations.Any(l => ids.Contains(l.WarehouseId)));
        }

        var rows = (await materials.ToListAsync(cancellationToken))
            .Where(m => query.Level is not { } level || m.Level == level)
            .OrderBy(m => m.Code, CodeComparer.Instance)
            .ToList();
        return (rows, scope);
    }

    private static async Task<HashSet<Guid>> SubtreeAsync(IApplicationDbContext db, Guid warehouseId, CancellationToken cancellationToken)
    {
        var parents = await db.Warehouses.AsNoTracking().Select(w => new { w.Id, w.ParentId }).ToListAsync(cancellationToken);
        var ids = new HashSet<Guid> { warehouseId };
        bool added;
        do
        {
            added = false;
            foreach (var w in parents.Where(w => w.ParentId is { } parent && ids.Contains(parent) && !ids.Contains(w.Id)))
            {
                ids.Add(w.Id);
                added = true;
            }
        }
        while (added);

        return ids;
    }
}
