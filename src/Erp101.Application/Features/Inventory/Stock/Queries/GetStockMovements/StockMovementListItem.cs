using Erp101.Domain.Bom;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

/// <summary>One line of the movement log, with the card and place labels.</summary>
public sealed record StockMovementListItem(
    Guid Id,
    Guid MaterialId,
    string MaterialCode,
    string MaterialName,
    UnitOfMeasure Unit,
    StockMovementType Type,
    decimal Quantity,
    DateOnly Date,
    DateTimeOffset At,
    Guid WarehouseId,
    string WarehouseName,
    Guid? ShelfId,
    string? ShelfCode,
    decimal? UnitCost,
    decimal? SellPrice,
    ReceiptSource? Source,
    string DocumentNo,
    string Reference,
    DateOnly? ExpiryDate,
    Guid? TransferId,
    Guid? RequisitionId,
    Guid? OperationId,
    Guid? SupplierId,
    Guid? PurchaseId,
    Guid? CreatedBy);
