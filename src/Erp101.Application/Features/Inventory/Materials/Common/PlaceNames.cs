using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Common;

/// <summary>Warehouse and shelf labels for responses (a factory has a few warehouses and shelves, read in one go).</summary>
internal sealed record PlaceNames(IReadOnlyDictionary<Guid, (string Code, string Name)> Warehouses, IReadOnlyDictionary<Guid, string> Shelves)
{
    public static async Task<PlaceNames> LoadAsync(IApplicationDbContext db, CancellationToken cancellationToken)
    {
        var warehouses = await db.Warehouses.AsNoTracking().Include(w => w.Shelves).ToListAsync(cancellationToken);
        return new PlaceNames(
            warehouses.ToDictionary(w => w.Id, w => (w.Code, w.Name)),
            warehouses.SelectMany(w => w.Shelves).ToDictionary(s => s.Id, s => s.Code));
    }

    public string WarehouseName(Guid id) => Warehouses.TryGetValue(id, out var w) ? w.Name : string.Empty;

    public string? ShelfCode(Guid? id) => id is { } shelf && Shelves.TryGetValue(shelf, out var code) ? code : null;
}
