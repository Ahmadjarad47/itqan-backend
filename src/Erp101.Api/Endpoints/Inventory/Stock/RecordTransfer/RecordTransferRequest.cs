namespace Erp101.Api.Endpoints.Inventory.Stock.RecordTransfer;

public sealed record RecordTransferRequest(Guid MaterialId, StockPlace From, StockPlace To, decimal Quantity, DateOnly Date, string? Reference);
