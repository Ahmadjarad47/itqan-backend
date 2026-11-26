using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Stock.Common;

/// <summary>
/// One recorded movement. Quantity is signed (out is negative). <see cref="UnitCost"/>: purchase price (in) or the cost
/// charged per unit (out).
/// </summary>
public sealed record StockMovementResponse(
    Guid Id,
    Guid MaterialId,
    StockMovementType Type,
    decimal Quantity,
    DateOnly Date,
    DateTimeOffset At,
    Guid WarehouseId,
    Guid? ShelfId,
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
    Guid? PurchaseId);
