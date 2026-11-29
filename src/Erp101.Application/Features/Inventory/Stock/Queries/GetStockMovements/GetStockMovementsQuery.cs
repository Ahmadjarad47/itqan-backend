using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

/// <summary>The movement log, newest first.</summary>
public sealed record GetStockMovementsQuery(StockMovementFilter Filter, PageRequest Page) : IQuery<PagedList<StockMovementListItem>>;
