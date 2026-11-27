using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

/// <summary>
/// The stock level depends on summed locations, so the filtered cards are read with their locations and paged in
/// memory (a factory has hundreds to a few thousand cards).
/// </summary>
internal sealed class GetMaterialsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetMaterialsQuery, PagedList<MaterialListItem>>
{
    public async ValueTask<Result<PagedList<MaterialListItem>>> Handle(GetMaterialsQuery query, CancellationToken cancellationToken)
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
            scope = await SubtreeAsync(warehouseId, cancellationToken);
            var ids = scope.ToList();
            materials = materials.Where(m => m.Locations.Any(l => ids.Contains(l.WarehouseId)));
        }

        var rows = (await materials.ToListAsync(cancellationToken))
            .Where(m => query.Level is not { } level || m.Level == level)
            .OrderBy(m => m.Code, CodeComparer.Instance)
            .ToList();

        var items = rows
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .Select(m => new MaterialListItem(
                m.Id,
                m.Code,
                m.Name,
                m.Kind,
                m.Unit,
                m.CategoryId,
                m.NatureId,
                m.CostMethod,
                m.Stock,
                scope is null ? null : m.Locations.Where(l => scope.Contains(l.WarehouseId)).Sum(l => l.Quantity),
                m.MinStock,
                m.MaxStock,
                m.UnitCost,
                Math.Round(m.Stock * m.UnitCost, 2),
                m.Level,
                m.CustomFields))
            .ToList();

        return new PagedList<MaterialListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, rows.Count);
    }

    private async Task<HashSet<Guid>> SubtreeAsync(Guid warehouseId, CancellationToken cancellationToken)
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
