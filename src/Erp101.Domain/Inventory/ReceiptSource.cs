namespace Erp101.Domain.Inventory;

/// <summary>How an incoming quantity was obtained. <c>supply</c> is a purchase request received into the warehouse (part 06).</summary>
public enum ReceiptSource
{
    Invoice = 0,
    Opening = 1,
    Return = 2,
    Other = 3,
    Supply = 4,
}
