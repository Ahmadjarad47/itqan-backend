namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementTotals;

/// <summary>Values are quantity times the price recorded on the movement.</summary>
public sealed record StockMovementTotalsResponse(int InCount, decimal InValue, int OutCount, decimal OutValue);
