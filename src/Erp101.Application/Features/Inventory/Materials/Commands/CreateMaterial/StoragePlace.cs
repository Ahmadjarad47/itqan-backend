namespace Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;

/// <summary>M4: a designated place for the card, without stock yet.</summary>
public sealed record StoragePlace(Guid WarehouseId, Guid? ShelfId);
