namespace Erp101.Api.Endpoints.Inventory.Materials.AddMaterialLocation;

public sealed record AddMaterialLocationRequest(Guid WarehouseId, Guid? ShelfId);
