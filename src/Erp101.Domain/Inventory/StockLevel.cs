namespace Erp101.Domain.Inventory;

/// <summary>Stock against the card's minimum and maximum.</summary>
public enum StockLevel
{
    Empty = 0,
    Low = 1,
    Ok = 2,
    Over = 3,
}
