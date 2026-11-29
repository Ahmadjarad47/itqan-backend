using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovements;

namespace Erp101.Application.Features.Inventory.Stock.Queries.GetStockMovementGroups;

/// <summary>The matching movements added up per card, day, type or receipt document. A page of groups, each complete.</summary>
public sealed record GetStockMovementGroupsQuery(StockMovementFilter Filter, MovementGrouping By, PageRequest Page)
    : IQuery<PagedList<StockMovementGroup>>;
