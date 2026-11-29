using System.Globalization;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

/// <summary>
/// Which movements a screen is looking at. The page, the grouped views and the totals all apply the same filter here, so
/// their figures always agree. Dates are the business date, both ends inclusive; a warehouse stands for its whole subtree;
/// <see cref="Direction"/> leaves transfers out (they move stock without adding or removing any).
/// </summary>
public sealed record StockMovementFilter(
    Guid? MaterialId = null,
    Guid? WarehouseId = null,
    StockMovementType? Type = null,
    DateOnly? From = null,
    DateOnly? To = null,
    MovementDirection? Direction = null,
    ReceiptSource? Source = null,
    Guid? SupplierId = null,
    string? Search = null,
    string? DocumentNo = null,
    Guid? MovementId = null)
{
    private string? Term => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    /// <summary>True when no filter narrows the whole ledger.</summary>
    public bool IsEmpty => this with { Search = null } == new StockMovementFilter() && Term is null;

    /// <summary>The same text for the same filter, for caching what is computed from it.</summary>
    public string CacheKey => string.Create(
        CultureInfo.InvariantCulture,
        $"{MaterialId}:{WarehouseId}:{Type}:{From:yyyy-MM-dd}:{To:yyyy-MM-dd}:{Direction}:{Source}:{SupplierId}:{Term}:{DocumentNo}:{MovementId}");

    internal async Task<IQueryable<StockMovement>> ApplyAsync(IApplicationDbContext db, CancellationToken cancellationToken)
    {
        var movements = db.StockMovements.AsNoTracking()
            .Where(m => (MaterialId == null || m.MaterialId == MaterialId)
                        && (Type == null || m.Type == Type)
                        && (From == null || m.Date >= From)
                        && (To == null || m.Date <= To)
                        && (Source == null || m.Source == Source)
                        && (SupplierId == null || m.SupplierId == SupplierId)
                        && (DocumentNo == null || m.DocumentNo == DocumentNo)
                        && (MovementId == null || m.Id == MovementId));

        if (WarehouseId is { } warehouseId)
        {
            var parents = await db.Warehouses.AsNoTracking().Select(w => new { w.Id, w.ParentId }).ToListAsync(cancellationToken);
            var subtree = new WarehouseTree(parents.Select(w => (w.Id, w.ParentId))).Subtree(warehouseId).ToList();
            movements = movements.Where(m => subtree.Contains(m.WarehouseId));
        }

        if (Direction is { } direction)
        {
            movements = movements.Where(m => m.Type != StockMovementType.Transfer);
            movements = direction == MovementDirection.In ? movements.Where(m => m.Quantity > 0) : movements.Where(m => m.Quantity < 0);
        }

        if (Term is { } term)
        {
            movements = movements.Where(m => m.DocumentNo.Contains(term) || m.Reference.Contains(term)
                                             || db.Materials.Any(c => c.Id == m.MaterialId && (c.Code.Contains(term) || c.Name.Contains(term))));
        }

        return movements;
    }
}
