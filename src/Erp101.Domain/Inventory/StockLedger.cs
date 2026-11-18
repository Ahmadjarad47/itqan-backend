namespace Erp101.Domain.Inventory;

/// <summary>
/// S4: replays a card's movements in order (date, then recording time) and values the stock with FIFO or the weighted
/// average cost, as the front end's <c>buildLedger</c>. Transfers only move quantities between locations.
/// </summary>
public sealed class StockLedger
{
    private StockLedger(IReadOnlyList<LedgerRow> rows, decimal quantity, decimal value, decimal unitCost, decimal averageCost, IReadOnlyList<CostLot> lots)
    {
        Rows = rows;
        Quantity = quantity;
        Value = value;
        UnitCost = unitCost;
        AverageCost = averageCost;
        Lots = lots;
    }

    public IReadOnlyList<LedgerRow> Rows { get; }

    public decimal Quantity { get; }

    public decimal Value { get; }

    /// <summary>Cost of the next unit by the card's method: the oldest lot (FIFO) or the average.</summary>
    public decimal UnitCost { get; }

    public decimal AverageCost { get; }

    public IReadOnlyList<CostLot> Lots { get; }

    /// <summary><paramref name="fallbackCost"/> prices movements before any receipt (the card's initial cost).</summary>
    public static StockLedger Build(IEnumerable<StockMovement> movements, CostMethod method, decimal fallbackCost)
    {
        var lots = new List<CostLot>();
        decimal quantity = 0, value = 0, lastCost = fallbackCost;
        var rows = new List<LedgerRow>();

        foreach (var movement in movements.OrderBy(m => m.Date).ThenBy(m => m.At))
        {
            decimal? unitPrice = null, amount = null, issuedCost = null;
            var qty = movement.Quantity;

            if (movement.Type == StockMovementType.Transfer)
            {
                // Neutral for valuation; listed in the history for traceability.
            }
            else if (qty > 0)
            {
                var price = movement.UnitCost ?? (quantity > 0 ? value / quantity : lastCost);
                lots.Add(new CostLot(movement.Date, qty, price, movement.ExpiryDate, string.IsNullOrEmpty(movement.DocumentNo) ? movement.Reference : movement.DocumentNo));
                quantity += qty;
                value += qty * price;
                lastCost = price;
                unitPrice = price;
                amount = qty * price;
            }
            else if (qty < 0)
            {
                var outQty = -qty;
                var average = quantity > 0 ? value / quantity : lastCost;
                var (fifoCost, remainingLots) = ConsumeFifo(lots, outQty);
                lots = remainingLots;
                var cost = method == CostMethod.Fifo ? fifoCost : outQty * average;
                issuedCost = cost;
                quantity = Math.Max(0, quantity - outQty);
                value = quantity > 0 ? Math.Max(0, value - cost) : 0;
                if (method == CostMethod.Average)
                {
                    // Batches stay FIFO for expiry tracking but are revalued at the average cost.
                    var revalued = quantity > 0 ? value / quantity : average;
                    lots = [.. lots.Select(l => l with { UnitCost = revalued })];
                }

                unitPrice = movement.SellPrice ?? cost / outQty;
                amount = movement.SellPrice is { } sell ? sell * outQty : cost;
            }

            rows.Add(new LedgerRow(movement, unitPrice, amount, issuedCost, quantity, quantity > 0 ? value / quantity : lastCost, Math.Round(value, 2)));
        }

        var averageCost = quantity > 0 ? value / quantity : lastCost;
        var unitCost = method == CostMethod.Fifo ? (lots.Count > 0 ? lots[0].UnitCost : lastCost) : averageCost;
        return new StockLedger(rows, quantity, value, unitCost, averageCost, lots);
    }

    /// <summary>Takes <paramref name="quantity"/> from the oldest lots first; any excess is priced at the last lot's cost.</summary>
    public static (decimal Cost, List<CostLot> Lots) ConsumeFifo(IReadOnlyList<CostLot> lots, decimal quantity)
    {
        var remaining = quantity;
        decimal cost = 0;
        var next = new List<CostLot>();
        foreach (var lot in lots)
        {
            if (remaining <= 0)
            {
                next.Add(lot);
                continue;
            }

            var taken = Math.Min(lot.Quantity, remaining);
            cost += taken * lot.UnitCost;
            remaining -= taken;
            if (lot.Quantity - taken > 0)
            {
                next.Add(lot with { Quantity = lot.Quantity - taken });
            }
        }

        if (remaining > 0)
        {
            cost += remaining * (lots.Count > 0 ? lots[^1].UnitCost : 0);
        }

        return (cost, next);
    }
}
