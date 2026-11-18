namespace Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;

/// <summary>M4: quantity already on hand in one place, at its own purchase price.</summary>
public sealed record OpeningStock(Guid WarehouseId, Guid? ShelfId, decimal Quantity, decimal UnitCost, DateOnly? ExpiryDate);
