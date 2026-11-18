using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Reports.Common;

/// <summary>T3 and T4, shared by their own reports and by the dashboard's alerts (T6).</summary>
internal static class StockReports
{
    /// <summary>T3: cards outside their min/max band (the level uses the total stock), empty first.</summary>
    public static IReadOnlyList<(Material Material, decimal Quantity, StockLevel Level)> Critical(InventoryData data, IReadOnlySet<Guid>? scope)
    {
        int Order(StockLevel level) => level switch { StockLevel.Empty => 0, StockLevel.Low => 1, StockLevel.Over => 2, _ => 3 };
        return [.. data.Materials
            .Where(m => scope is null || m.Locations.Any(l => scope.Contains(l.WarehouseId)))
            .Select(m => (Material: m, Quantity: InventoryData.QuantityIn(m, scope), m.Level))
            .Where(x => x.Level != StockLevel.Ok)
            .OrderBy(x => Order(x.Level))
            .ThenBy(x => x.Material.Code, CodeComparer.Instance)];
    }

    /// <summary>T4: remaining lots expiring within <paramref name="days"/> days (or already expired), soonest first.</summary>
    public static async Task<IReadOnlyList<(Material Material, CostLot Lot, int Days)>> ExpiringAsync(
        IApplicationDbContext db, InventoryData data, IReadOnlySet<Guid>? scope, int days, DateOnly today, CancellationToken cancellationToken)
    {
        var limit = today.AddDays(days);
        var cards = data.Materials
            .Where(m => scope is null ? m.Stock > 0 : m.Locations.Any(l => scope.Contains(l.WarehouseId) && l.Quantity > 0))
            .ToDictionary(m => m.Id);
        var ids = cards.Keys.ToList();

        // Only cards that ever received a batch with an expiry date need their ledger.
        var withExpiry = await db.StockMovements.AsNoTracking()
            .Where(m => ids.Contains(m.MaterialId) && m.ExpiryDate != null)
            .Select(m => m.MaterialId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var movements = (await db.StockMovements.AsNoTracking().Where(m => withExpiry.Contains(m.MaterialId)).ToListAsync(cancellationToken))
            .ToLookup(m => m.MaterialId);

        return [.. withExpiry
            .SelectMany(id =>
            {
                var card = cards[id];
                return StockLedger.Build(movements[id], card.CostMethod, card.UnitCost).Lots
                    .Where(l => l.ExpiryDate is { } expiry && expiry <= limit && l.Quantity > 0)
                    .Select(l => (Material: card, Lot: l, Days: l.ExpiryDate!.Value.DayNumber - today.DayNumber));
            })
            .OrderBy(x => x.Lot.ExpiryDate)];
    }
}
