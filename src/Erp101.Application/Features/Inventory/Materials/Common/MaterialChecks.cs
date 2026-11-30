using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Materials.Common;

internal static class MaterialChecks
{
    /// <summary>M1 (code unique) and the category / nature exist in their own list.</summary>
    public static async Task<Result> CanSaveAsync(
        IApplicationDbContext db, string code, Guid? categoryId, Guid? natureId, Guid? selfId, CancellationToken cancellationToken)
    {
        if (await db.Materials.AnyAsync(m => m.Code == code && m.Id != selfId, cancellationToken))
        {
            return MaterialErrors.CodeTaken;
        }

        if (categoryId is { } category && !await db.CatalogOptions.AnyAsync(o => o.Id == category && o.List == CatalogList.Category, cancellationToken))
        {
            return MaterialErrors.CategoryNotFound;
        }

        if (natureId is { } nature && !await db.CatalogOptions.AnyAsync(o => o.Id == nature && o.List == CatalogList.Nature, cancellationToken))
        {
            return MaterialErrors.NatureNotFound;
        }

        return Result.Success();
    }

    /// <summary>M1: the next free code for the category and nature codes (ITM when neither is chosen).</summary>
    public static async Task<string> SuggestCodeAsync(IApplicationDbContext db, Guid? categoryId, Guid? natureId, CancellationToken cancellationToken)
    {
        var ids = new[] { categoryId, natureId }.OfType<Guid>().ToList();
        var codes = await db.CatalogOptions.AsNoTracking().Where(o => ids.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.Code, cancellationToken);
        string? Code(Guid? id) => id is { } key && codes.TryGetValue(key, out var code) ? code : null;

        var taken = await db.Materials.Select(m => m.Code).ToListAsync(cancellationToken);
        return ItemCodes.Suggest([Code(categoryId), Code(natureId)], taken.ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>S3: the warehouse exists and the shelf, when given, belongs to it.</summary>
    public static async Task<Result> PlaceExistsAsync(IApplicationDbContext db, Guid warehouseId, Guid? shelfId, CancellationToken cancellationToken)
    {
        var exists = shelfId is { } shelf
            ? await db.Warehouses.AnyAsync(w => w.Id == warehouseId && w.Shelves.Any(s => s.Id == shelf), cancellationToken)
            : await db.Warehouses.AnyAsync(w => w.Id == warehouseId, cancellationToken);
        return exists ? Result.Success() : StockErrors.InvalidLocation;
    }
}
