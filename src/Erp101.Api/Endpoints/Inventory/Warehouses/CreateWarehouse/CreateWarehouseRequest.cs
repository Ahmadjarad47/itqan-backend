namespace Erp101.Api.Endpoints.Inventory.Warehouses.CreateWarehouse;

/// <summary><see cref="ParentId"/> makes it a sub-warehouse.</summary>
public sealed record CreateWarehouseRequest(string Code, string Name, string? Address, string? Phones, Guid? ManagerId, Guid? ParentId);
