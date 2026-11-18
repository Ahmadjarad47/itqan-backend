namespace Erp101.Api.Endpoints.Inventory.Stock.RecordTransfer;

/// <summary>One end of a transfer.</summary>
public sealed record StockPlace(Guid WarehouseId, Guid? ShelfId);
