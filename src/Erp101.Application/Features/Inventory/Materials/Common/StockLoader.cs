using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Common;

internal static class StockLoader
{
    /// <summary>The advisory lock every stock change of one card takes before it reads the card (see <see cref="LoadAsync"/>).</summary>
    public const string Lock = "inventory:stock";

    /// <summary>
    /// The card (tracked, with its locations) and its movement history in ledger order, read after taking the card's lock (inside the
    /// caller's transaction). Two movements on one card now wait for each other and both see the other's result, instead of the second
    /// failing with 412 "changed by another user" (38 of 40 concurrent write-offs used to fail although the stock covered them).
    /// Movements on different cards do not wait for each other.
    /// </summary>
    public static async Task<(Material? Material, IReadOnlyList<StockMovement> History)> LoadAsync(
        IApplicationDbContext db, IDbLocks locks, Guid materialId, CancellationToken cancellationToken)
    {
        await locks.LockAsync(Lock, materialId, cancellationToken);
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

    /// <summary>Locks several cards in one fixed order (by id), so two changes over the same cards cannot deadlock.</summary>
    public static async Task LockAllAsync(IDbLocks locks, IEnumerable<Guid> materialIds, CancellationToken cancellationToken)
    {
        foreach (var id in materialIds.Distinct().Order())
        {
            await locks.LockAsync(Lock, id, cancellationToken);
        }
    }
}
