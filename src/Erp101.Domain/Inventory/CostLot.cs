namespace Erp101.Domain.Inventory;

/// <summary>A received batch still (partly) on hand, oldest first.</summary>
public sealed record CostLot(DateOnly Date, decimal Quantity, decimal UnitCost, DateOnly? ExpiryDate, string Reference);
