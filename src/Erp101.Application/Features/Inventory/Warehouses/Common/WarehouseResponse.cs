namespace Erp101.Application.Features.Inventory.Warehouses.Common;

/// <summary>One warehouse with its shelves (by code). <see cref="Version"/> is sent as the ETag and covers the shelves.</summary>
public sealed record WarehouseResponse(
    Guid Id,
    string Code,
    string Name,
    string Address,
    string Phones,
    Guid? ManagerId,
    Guid? ParentId,
    IReadOnlyList<ShelfResponse> Shelves,
    DateTimeOffset CreatedAt,
    uint Version);
