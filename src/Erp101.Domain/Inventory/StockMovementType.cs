namespace Erp101.Domain.Inventory;

/// <summary>Kind of stock movement. Operation consumption (<c>consumption</c>) comes with part 05b.</summary>
public enum StockMovementType
{
    Receipt = 0,
    Issue = 1,
    Writeoff = 2,
    Transfer = 3,
    Adjustment = 4,
}
