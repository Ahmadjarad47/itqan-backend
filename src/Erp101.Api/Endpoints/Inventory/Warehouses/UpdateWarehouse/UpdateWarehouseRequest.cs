namespace Erp101.Api.Endpoints.Inventory.Warehouses.UpdateWarehouse;

public sealed record UpdateWarehouseRequest(string Code, string Name, string? Address, string? Phones, Guid? ManagerId, Guid? ParentId);
