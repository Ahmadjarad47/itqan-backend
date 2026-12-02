namespace Erp101.Domain.Production;

/// <summary>What one produced unit costs at one routing operation, and over a whole route (spec 12, L7 to L11).</summary>
public static class OperationCosting
{
    /// <summary>
    /// Labour, consumables and subcontracting, from the operation's own prices (never the station's current one, L5):
    /// <list type="bullet">
    /// <item>on the factory floor by the hour: setup (spread over the lot) and run time × (machine + worker rate), plus the consumables;</item>
    /// <item>on the factory floor as a lump sum: that one amount per unit, which already covers the consumables (L7b);</item>
    /// <item>elsewhere (another part of the company, or a contractor): the cost of the unit, the same for both (L8). Part 04 data
    /// that priced company work by hours keeps that calculation until it is edited (L9).</item>
    /// </list>
    /// A consumable without a known price counts as free.
    /// </summary>
    public static OperationCost Breakdown(RoutingOperation operation, IReadOnlyDictionary<Guid, decimal> materialCosts, decimal lotSize)
    {
        var lot = Math.Max(1, lotSize);
        var consumables = operation.Consumables.Sum(c => c.Quantity * materialCosts.GetValueOrDefault(c.MaterialId));
        if (operation.Location != OperationLocation.Internal)
        {
            var legacy = operation.Location == OperationLocation.Company && operation.ExternalUnitCost == 0 && operation.CompanyHourlyRate > 0;
            return new OperationCost(0, consumables, legacy ? operation.PlannedHours * operation.CompanyHourlyRate / lot : operation.ExternalUnitCost);
        }

        if (operation.CostMode == OperationCostMode.Lump)
        {
            return new OperationCost(operation.LumpUnitCost, 0, 0);
        }

        var rate = operation.MachineHourlyRate + operation.WorkerHourlyRate;
        var labour = (operation.SetupMinutes / 60 * rate / lot) + (operation.RunMinutesPerUnit / 60 * rate);
        return new OperationCost(labour, consumables, 0);
    }

    public static decimal UnitCost(RoutingOperation operation, IReadOnlyDictionary<Guid, decimal> materialCosts, decimal lotSize) =>
        Breakdown(operation, materialCosts, lotSize).Total;

    /// <summary>
    /// L11: the cost of one unit over a route. The operations of a group give way to the group's price, counted once.
    /// <paramref name="groupCosts"/> is the price of each group by id.
    /// </summary>
    public static decimal RouteUnitCost(
        IEnumerable<RoutingOperation> route,
        IReadOnlyDictionary<Guid, decimal> groupCosts,
        IReadOnlyDictionary<Guid, decimal> materialCosts,
        decimal lotSize)
    {
        var operations = route.ToList();
        var alone = operations.Where(o => o.GroupId is null).Sum(o => UnitCost(o, materialCosts, lotSize));
        var grouped = operations.Where(o => o.GroupId is not null).Select(o => o.GroupId!.Value).Distinct().Sum(id => groupCosts.GetValueOrDefault(id));
        return alone + grouped;
    }

    /// <summary>The operation's own completion, 0–100: by percentage, or by the quantity done out of the lot.</summary>
    public static decimal Progress(RoutingOperation operation, decimal lotSize) =>
        operation.Completed ? 100
        : Math.Clamp(
            operation.ProgressMode == ProgressMode.Percent ? operation.ProgressPercent : operation.CompletedQuantity / Math.Max(1, lotSize) * 100,
            0,
            100);
}
