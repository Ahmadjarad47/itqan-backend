using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseStock;

/// <summary>One card at one place. <c>Level</c> compares the card's whole stock with its limits, not this place's quantity.</summary>
public sealed record WarehouseStockRow(
    Guid MaterialId,
    string Code,
    string Name,
    UnitOfMeasure Unit,
    Guid WarehouseId,
    Guid? ShelfId,
    decimal Quantity,
    decimal UnitCost,
    decimal Value,
    StockLevel Level);
