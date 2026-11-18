namespace Erp101.Domain.Inventory;

/// <summary>Kind of stock movement.</summary>
public enum StockMovementType
{
    Receipt = 0,
    Issue = 1,
    Writeoff = 2,
    Transfer = 3,
    Adjustment = 4,

    /// <summary>Consumables taken by a completed production operation (spec 05b, P3).</summary>
    Consumption = 5,
}
