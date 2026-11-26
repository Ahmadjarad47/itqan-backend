using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

internal static class PurchaseChecks
{
    public static async Task<Result> SupplierExistsAsync(IApplicationDbContext db, Guid supplierId, CancellationToken cancellationToken) =>
        await db.Suppliers.AnyAsync(s => s.Id == supplierId, cancellationToken) ? Result.Success() : PurchaseErrors.SupplierNotFound;

    public static async Task<Result> WarehouseExistsAsync(IApplicationDbContext db, Guid? warehouseId, CancellationToken cancellationToken) =>
        warehouseId is not { } id || await db.Warehouses.AnyAsync(w => w.Id == id, cancellationToken) ? Result.Success() : PurchaseErrors.WarehouseNotFound;

    public static async Task<Result> MaterialExistsAsync(IApplicationDbContext db, Guid? materialId, CancellationToken cancellationToken) =>
        materialId is not { } id || await db.Materials.AnyAsync(m => m.Id == id, cancellationToken) ? Result.Success() : PurchaseErrors.MaterialNotFound;

    /// <summary>R1: PR-&lt;year&gt;-&lt;NNN&gt;, one after the year's highest.</summary>
    public static async Task<string> NextNumberAsync(IApplicationDbContext db, int year, CancellationToken cancellationToken)
    {
        var prefix = PurchaseNumbers.Prefix(year);
        var numbers = await db.PurchaseRequests.Where(p => p.Number.StartsWith(prefix)).Select(p => p.Number).ToListAsync(cancellationToken);
        return PurchaseNumbers.Next(year, numbers);
    }
}
