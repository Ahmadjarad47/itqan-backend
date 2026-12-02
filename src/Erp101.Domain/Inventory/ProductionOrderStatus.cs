namespace Erp101.Domain.Inventory;

/// <summary>Spec 13: an order starts <c>reserved</c> (the contract is signed, the materials are held) and moves to production once.</summary>
public enum ProductionOrderStatus
{
    Reserved = 0,
    InProduction = 1,
    Cancelled = 2,
}
