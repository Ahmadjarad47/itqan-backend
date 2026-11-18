namespace Erp101.Domain.Inventory;

/// <summary>How a card's stock is valued: first in first out, or the weighted average cost.</summary>
public enum CostMethod
{
    Fifo = 0,
    Average = 1,
}
