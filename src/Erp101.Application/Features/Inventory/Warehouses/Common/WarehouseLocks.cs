using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Warehouses.Common;

internal static class WarehouseLocks
{
    /// <summary>The one lock every change of the warehouse hierarchy takes: two moves checked apart could form a cycle.</summary>
    public const string Tree = "inventory:warehouse-tree";

    /// <summary>
    /// Holds the warehouses stock is about to enter, so none can be deleted (or lose a shelf) before the movement is saved.
    /// Outgoing stock needs no lock: a warehouse or shelf with movements cannot be deleted.
    /// </summary>
    public static async Task<Result> HoldAsync(IDbLocks locks, IEnumerable<Guid> warehouseIds, CancellationToken cancellationToken)
    {
        foreach (var id in warehouseIds.Distinct().Order())
        {
            if (!await locks.LockRowAsync<Warehouse>(id, RowLock.Share, cancellationToken))
            {
                return StockErrors.InvalidLocation;
            }
        }

        return Result.Success();
    }
}
