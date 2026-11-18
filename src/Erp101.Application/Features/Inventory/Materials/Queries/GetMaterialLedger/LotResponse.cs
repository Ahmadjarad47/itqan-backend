namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;

/// <summary>A received batch still on hand, oldest first.</summary>
public sealed record LotResponse(DateOnly Date, decimal Quantity, decimal UnitCost, DateOnly? ExpiryDate, string Reference);
