using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Stock.RecordReceipt;

public sealed record RecordReceiptRequest(
    Guid MaterialId,
    Guid WarehouseId,
    Guid? ShelfId,
    decimal Quantity,
    decimal UnitCost,
    DateOnly Date,
    ReceiptSource Source,
    string? DocumentNo,
    string? Reference,
    DateOnly? ExpiryDate);
