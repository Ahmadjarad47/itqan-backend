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
    public static Result Post(Material material, IReadOnlyCollection<StockMovement> history, IReadOnlyList<StockMovement> movements)
    {
        foreach (var movement in movements)
        {
            var available = material.QuantityAt(movement.WarehouseId, movement.ShelfId);
            if (movement.IsOutgoing && available < -movement.Quantity)
            {
                return StockErrors.Insufficient(available);
            }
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

    /// <summary>S8: after the card's cost method changes, its unit cost is read again from the whole history.</summary>
    public static void Revalue(Material material, IReadOnlyCollection<StockMovement> history)
    {
        if (history.Count > 0)
        {
            material.SetUnitCost(StockLedger.Build(history, material.CostMethod, material.UnitCost).UnitCost);
        }
    }
}
