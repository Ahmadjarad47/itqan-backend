using Erp101.Domain.Inventory;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

internal static class PurchaseChecks
{
    // Each of these holds the row until the request is saved, so it cannot be deleted in between.
    public static async Task<Result> SupplierExistsAsync(IDbLocks locks, Guid supplierId, CancellationToken cancellationToken) =>
        await locks.LockRowAsync<Supplier>(supplierId, RowLock.Share, cancellationToken) ? Result.Success() : PurchaseErrors.SupplierNotFound;

    public static async Task<Result> WarehouseExistsAsync(IDbLocks locks, Guid? warehouseId, CancellationToken cancellationToken) =>
        warehouseId is not { } id || await locks.LockRowAsync<Warehouse>(id, RowLock.Share, cancellationToken)
            ? Result.Success()
            : PurchaseErrors.WarehouseNotFound;

    public static async Task<Result> MaterialExistsAsync(IDbLocks locks, Guid? materialId, CancellationToken cancellationToken) =>
        materialId is not { } id || await locks.LockRowAsync<Material>(id, RowLock.Share, cancellationToken)
            ? Result.Success()
            : PurchaseErrors.MaterialNotFound;

    /// <summary>R1: PR-&lt;year&gt;-&lt;NNN&gt;, one after the year's highest.</summary>
    /// <summary>
    /// R1: PR-&lt;year&gt;-&lt;NNN&gt; from the year's counter (number_counters), which stays locked until the save ends: two requests made at
    /// the same moment no longer compute the same "highest + 1" (only a few of 60 used to be saved, the others failed as duplicates).
    /// The highest number already in the table is the counter's floor, so it continues after existing data.
    /// </summary>
    public static async Task<string> NextNumberAsync(IApplicationDbContext db, INumberSequence sequence, int year, CancellationToken cancellationToken)
    {
        var prefix = PurchaseNumbers.Prefix(year);
        var numbers = await db.PurchaseRequests.IgnoreQueryFilters().Where(p => p.Number.StartsWith(prefix)).Select(p => p.Number).ToListAsync(cancellationToken);
        var next = await sequence.NextAsync(prefix.TrimEnd('-'), PurchaseNumbers.Highest(year, numbers), cancellationToken);
        return PurchaseNumbers.Format(year, next);
    }
}
