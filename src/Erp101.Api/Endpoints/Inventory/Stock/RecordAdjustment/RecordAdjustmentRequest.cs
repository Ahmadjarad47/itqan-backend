namespace Erp101.Api.Endpoints.Inventory.Stock.RecordAdjustment;

/// <summary><see cref="CountedQuantity"/>: what was counted at the place; the server records the difference.</summary>
public sealed record RecordAdjustmentRequest(Guid MaterialId, Guid WarehouseId, Guid? ShelfId, decimal CountedQuantity, DateOnly Date, string Reference);
