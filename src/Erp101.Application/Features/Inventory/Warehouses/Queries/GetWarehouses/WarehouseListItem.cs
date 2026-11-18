namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouses;

/// <summary>
/// <see cref="Path"/> is «main / sub». <see cref="ItemCount"/> and <see cref="StockValue"/> (quantity × card unit cost)
/// count this warehouse only, not its sub-warehouses.
/// </summary>
public sealed record WarehouseListItem(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    int Depth,
    string Path,
    Guid? ManagerId,
    int ShelfCount,
    int ItemCount,
    decimal StockValue);
