namespace Erp101.Domain.Inventory;

/// <summary>How an incoming quantity was obtained. Supply requests (<c>supply</c>) come with part 06.</summary>
public enum ReceiptSource
{
    Invoice = 0,
    Opening = 1,
    Return = 2,
    Other = 3,
}
