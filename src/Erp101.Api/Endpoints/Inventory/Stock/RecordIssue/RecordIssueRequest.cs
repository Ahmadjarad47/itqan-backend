using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Stock.RecordIssue;

/// <summary>Without <see cref="WarehouseId"/> the quantity is taken from the fullest places first.</summary>
public sealed record RecordIssueRequest(
    Guid MaterialId,
    StockMovementType Type,
    Guid? WarehouseId,
    Guid? ShelfId,
    decimal Quantity,
    DateOnly Date,
    string Reference,
    string? DocumentNo,
    decimal? SellPrice,
    Guid? ProductionOrderId = null);
