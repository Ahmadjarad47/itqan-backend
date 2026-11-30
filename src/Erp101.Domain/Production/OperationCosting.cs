namespace Erp101.Domain.Production;

/// <summary>What one produced unit costs at one routing operation.</summary>
public static class OperationCosting
{
    /// <summary>
    /// Labour, consumables and subcontracting. Setup time, and the planned hours of work done elsewhere in the company, are
    /// spread over the lot. A consumable without a known price counts as free.
    /// </summary>
    public static decimal UnitCost(
        RoutingOperation operation, decimal hourlyRate, IReadOnlyDictionary<Guid, decimal> materialCosts, decimal lotSize) =>
        Breakdown(operation, hourlyRate, materialCosts, lotSize).Total;

    /// <summary>The same cost split into labour, consumables and subcontracting.</summary>
    public static OperationCost Breakdown(
        RoutingOperation operation, decimal hourlyRate, IReadOnlyDictionary<Guid, decimal> materialCosts, decimal lotSize)
    {
        var lot = Math.Max(1, lotSize);
        var labour = operation.Location switch
        {
            OperationLocation.Internal => (operation.SetupMinutes / 60 * hourlyRate / lot) + (operation.RunMinutesPerUnit / 60 * hourlyRate),
            OperationLocation.Company => operation.PlannedHours * operation.CompanyHourlyRate / lot,
            _ => 0,
        };
        var consumables = operation.Consumables.Sum(c => c.Quantity * materialCosts.GetValueOrDefault(c.MaterialId));
        var subcontract = operation.Location == OperationLocation.External ? operation.ExternalUnitCost : 0;
        return new OperationCost(labour, consumables, subcontract);
    }

    /// <summary>The operation's own completion, 0–100: by percentage, or by the quantity done out of the lot.</summary>
    public static decimal Progress(RoutingOperation operation, decimal lotSize) =>
        operation.Completed ? 100
        : Math.Clamp(
            operation.ProgressMode == ProgressMode.Percent ? operation.ProgressPercent : operation.CompletedQuantity / Math.Max(1, lotSize) * 100,
            0,
            100);
}
