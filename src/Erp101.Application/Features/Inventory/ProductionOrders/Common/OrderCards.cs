using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

internal static class OrderCards
{
    /// <summary>
    /// The cards of an order, locked (ascending id, after any named lock) and tracked with their locations, so what is read of their
    /// free stock stays true until the change is saved (C19). Call it inside <see cref="IUnitOfWork.InTransactionAsync{TResult}"/>.
    /// </summary>
    public static async Task<Dictionary<Guid, Material>> LockAsync(
        IApplicationDbContext db, IDbLocks locks, IEnumerable<Guid> materialIds, CancellationToken cancellationToken)
    {
        var ids = materialIds.Distinct().Order().ToList();
        foreach (var id in ids)
        {
            await locks.LockRowAsync<Material>(id, RowLock.Update, cancellationToken);
        }

        return await db.Materials.Include(m => m.Locations).Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, cancellationToken);
    }
}
