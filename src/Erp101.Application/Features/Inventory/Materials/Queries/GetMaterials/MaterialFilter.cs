using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

/// <summary>
/// The filtering, ordering and paging of the card list, shared by the list and by <c>view=full</c>. All of it runs in the
/// database, so only the cards of one page are loaded. The order is the column's natural collation (10 after 9).
/// </summary>
internal static class MaterialFilter
{
    /// <summary>
    /// One page of the cards matching the filters (with their locations), ordered by code, and how many match.
    /// <c>Scope</c> is the filtered warehouse and its sub-warehouses.
    /// </summary>
    public static async Task<(List<Material> Rows, int Total, HashSet<Guid>? Scope)> LoadPageAsync(
        IApplicationDbContext db, GetMaterialsQuery query, CancellationToken cancellationToken)
    {
        var materials = db.Materials.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            materials = materials.Where(m => m.Code.Contains(term) || m.Name.Contains(term) || m.Notes.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Code))
        {
            var code = query.Code.Trim().ToUpperInvariant(); // codes are stored in capitals
            materials = materials.Where(m => m.Code == code);
        }

        if (query.Kind is { } kind)
        {
            materials = materials.Where(m => m.Kind == kind);
        }

        if (query.CategoryId is { } category)
        {
            materials = materials.Where(m => m.CategoryId == category);
        }

        if (query.NatureId is { } nature)
        {
            materials = materials.Where(m => m.NatureId == nature);
        }

        HashSet<Guid>? scope = null;
        if (query.WarehouseId is { } warehouseId)
        {
            scope = await SubtreeAsync(db, warehouseId, cancellationToken);
            var ids = scope.ToList();
            materials = materials.Where(m => m.Locations.Any(l => ids.Contains(l.WarehouseId)));
        }

        if (query.Level is { } level)
        {
            materials = AtLevel(materials, level);
        }

        var total = await materials.CountAsync(cancellationToken);
        var rows = await Sorted(materials, query.Sort)
            .Include(m => m.Locations)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);
        return (rows, total, scope);
    }

    private static IQueryable<Material> Sorted(IQueryable<Material> materials, string? sort) => sort switch
    {
        "-code" => materials.OrderByDescending(m => m.Code),
        "name" => materials.OrderBy(m => m.Name).ThenBy(m => m.Code),
        "-name" => materials.OrderByDescending(m => m.Name).ThenBy(m => m.Code),
        "stock" => materials.OrderBy(m => m.Locations.Sum(l => l.Quantity)).ThenBy(m => m.Code),
        "-stock" => materials.OrderByDescending(m => m.Locations.Sum(l => l.Quantity)).ThenBy(m => m.Code),
        "value" => materials.OrderBy(m => m.Locations.Sum(l => l.Quantity) * m.UnitCost).ThenBy(m => m.Code),
        "-value" => materials.OrderByDescending(m => m.Locations.Sum(l => l.Quantity) * m.UnitCost).ThenBy(m => m.Code),
        _ => materials.OrderBy(m => m.Code),
    };

    /// <summary>
    /// <see cref="StockLevels.Of"/> as a database filter (a card's stock is the sum of its locations). The two must agree;
    /// an integration test compares them for every level.
    /// </summary>
    private static IQueryable<Material> AtLevel(IQueryable<Material> materials, StockLevel level) => level switch
    {
        StockLevel.Empty => materials.Where(m => m.MinStock > 0 && m.Locations.Sum(l => l.Quantity) <= 0),
        StockLevel.Low => materials.Where(m =>
            m.MinStock > 0 && m.Locations.Sum(l => l.Quantity) > 0 && m.Locations.Sum(l => l.Quantity) < m.MinStock),
        StockLevel.Over => materials.Where(m =>
            m.MaxStock > 0 && m.Locations.Sum(l => l.Quantity) > m.MaxStock
            && !(m.MinStock > 0 && m.Locations.Sum(l => l.Quantity) < m.MinStock)),
        _ => materials.Where(m =>
            !(m.MinStock > 0 && (m.Locations.Sum(l => l.Quantity) <= 0 || m.Locations.Sum(l => l.Quantity) < m.MinStock))
            && !(m.MaxStock > 0 && m.Locations.Sum(l => l.Quantity) > m.MaxStock)),
    };

    private static async Task<HashSet<Guid>> SubtreeAsync(IApplicationDbContext db, Guid warehouseId, CancellationToken cancellationToken)
    {
        var parents = await db.Warehouses.AsNoTracking().Select(w => new { w.Id, w.ParentId }).ToListAsync(cancellationToken);
        return new WarehouseTree(parents.Select(w => (w.Id, w.ParentId))).Subtree(warehouseId);
    }
}
