using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// Applies new movements to a card: moves the location quantities (S2: never below zero), charges the cost of outgoing
/// movements from the ledger (S4) and refreshes the card's unit cost. Every stock change goes through here.
/// </summary>
public static class StockPosting
{
    /// <param name="material">The card, loaded with its locations.</param>
    /// <param name="history">The card's movements before these ones.</param>
    /// <param name="movements">New movements of the same card, in order (a transfer's out leg first).</param>
    /// <param name="today">No movement may be dated after it (see <see cref="StockDates"/>).</param>
    /// <param name="fromReserved">
    /// Spec 13, C23/C24: how much of the card's hold the movements may take (an issue for the production order that holds it).
    /// A plain issue, write-off or consumption can only take what is not held; transfers and stock-count adjustments are never held back.
    /// </param>
    public static Result Post(
        Material material, IReadOnlyCollection<StockMovement> history, IReadOnlyList<StockMovement> movements, DateOnly today,
        decimal fromReserved = 0)
    {
        if (movements.Any(m => m.Date > today))
        {
            return StockErrors.FutureDate;
        }


        foreach (var movement in movements)
        {
            var available = material.QuantityAt(movement.WarehouseId, movement.ShelfId);
            if (movement.IsOutgoing && available < -movement.Quantity)
            {
                return StockErrors.Insufficient(available);
            }
        }

        // The location checks come first, so a plain shortage is still reported as one; this only protects what is held.
        var leaving = movements
            .Where(m => m.Type is StockMovementType.Issue or StockMovementType.Writeoff or StockMovementType.Consumption)
            .Sum(m => -m.Quantity);
        if (leaving > 0 && material.Reserved > 0 && material.Stock - leaving < material.Reserved - fromReserved)
        {
            return StockErrors.Reserved(Math.Max(0, material.Available + fromReserved));
        }

        var covered = CoveredOnTheirDates(history, movements);
        if (covered.IsFailure)
        {
            return covered;
        }

        foreach (var movement in movements)
        {
            material.ApplyStock(movement.WarehouseId, movement.ShelfId, movement.Quantity);
        }

        var ledger = StockLedger.Build([.. history, .. movements], material.CostMethod, material.UnitCost);
        var posted = movements.ToHashSet();
        foreach (var row in ledger.Rows.Where(r => r.IssuedCost is not null && posted.Contains(r.Movement)))
        {
            row.Movement.ChargeCost(row.IssuedCost!.Value / -row.Movement.Quantity);
        }

        material.SetUnitCost(ledger.UnitCost);
        return Result.Success();
    }

    /// <summary>
    /// An outgoing movement must have been possible on its own date: from that point on, the balance of its location must
    /// cover it everywhere. Otherwise the ledger would replay the issue before the stock arrived and value it at zero.
    /// </summary>
    private static Result CoveredOnTheirDates(IReadOnlyCollection<StockMovement> history, IReadOnlyList<StockMovement> movements)
    {
        var posted = history.ToList();
        foreach (var movement in movements)
        {
            posted.Add(movement);
            if (!movement.IsOutgoing)
            {
                continue;
            }

            decimal balance = 0;
            decimal? lowest = null;
            var reached = false;
            foreach (var entry in posted
                .Where(m => m.WarehouseId == movement.WarehouseId && m.ShelfId == movement.ShelfId)
                .OrderBy(m => m.Date)
                .ThenBy(m => m.At))
            {
                balance += entry.Quantity;
                reached |= ReferenceEquals(entry, movement);
                if (reached)
                {
                    lowest = lowest is { } low ? Math.Min(low, balance) : balance;
                }
            }

            if (lowest < 0)
            {
                return StockErrors.InsufficientAsOf(movement.Date, Math.Max(0, lowest.Value - movement.Quantity));
            }
        }

        return Result.Success();
    }

    /// <summary>S8: after the card's cost method changes, its unit cost is read again from the whole history.</summary>
    public static void Revalue(Material material, IReadOnlyCollection<StockMovement> history)
    {
        if (history.Count > 0)
        {
            material.SetUnitCost(StockLedger.Build(history, material.CostMethod, material.UnitCost).UnitCost);
        }
    }
}
