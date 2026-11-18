namespace Erp101.Application.Features.Inventory.Materials.Common;

/// <summary>Stock of the card in one place. A quantity of 0 is a designated storage place.</summary>
public sealed record MaterialLocationResponse(Guid WarehouseId, string WarehouseName, Guid? ShelfId, string? ShelfCode, decimal Quantity);
