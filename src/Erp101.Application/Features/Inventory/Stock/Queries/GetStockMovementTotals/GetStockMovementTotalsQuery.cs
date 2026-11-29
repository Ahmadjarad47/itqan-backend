using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementTotals;

/// <summary>What came in and what went out among the matching movements, transfers left out.</summary>
public sealed record GetStockMovementTotalsQuery(StockMovementFilter Filter) : IQuery<StockMovementTotalsResponse>;
