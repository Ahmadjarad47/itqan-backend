using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialLedger;

/// <summary>
/// One movement with the balance after it. <see cref="UnitPrice"/>: purchase price (in), selling price or cost (out).
/// <see cref="IssuedCost"/>: the cost charged to an outgoing quantity.
/// </summary>
public sealed record LedgerRowResponse(
    Guid MovementId,
    StockMovementType Type,
    DateOnly Date,
    DateTimeOffset At,
    Guid WarehouseId,
    string WarehouseName,
    Guid? ShelfId,
    string? ShelfCode,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? Amount,
    decimal? IssuedCost,
    decimal BalanceQuantity,
    decimal AverageCost,
    decimal BalanceValue,
    ReceiptSource? Source,
    string DocumentNo,
    string Reference,
    Guid? TransferId);
