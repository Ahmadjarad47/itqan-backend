using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Common;

internal static class StockLoader
{
    /// <summary>The card (tracked, with its locations) and its movement history in ledger order.</summary>
    public static async Task<(Material? Material, IReadOnlyList<StockMovement> History)> LoadAsync(
        IApplicationDbContext db, Guid materialId, CancellationToken cancellationToken)
    {
        var material = await db.Materials.Include(m => m.Locations).SingleOrDefaultAsync(m => m.Id == materialId, cancellationToken);
        if (material is null)
        {
            return (null, []);
        }

        var history = await db.StockMovements.AsNoTracking()
            .Where(m => m.MaterialId == materialId)
            .OrderBy(m => m.Date).ThenBy(m => m.At)
            .ToListAsync(cancellationToken);
        return (material, history);
    }
}
