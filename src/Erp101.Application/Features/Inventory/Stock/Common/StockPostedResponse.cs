namespace Erp101.Application.Features.Inventory.Stock.Common;

/// <summary>What a stock operation recorded, and the card's stock and unit cost after it.</summary>
public sealed record StockPostedResponse(Guid MaterialId, decimal Stock, decimal UnitCost, IReadOnlyList<StockMovementResponse> Movements);
