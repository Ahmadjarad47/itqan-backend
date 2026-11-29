using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouseStock;

/// <summary>
/// What a warehouse holds, one row per card and place. <c>IncludeChildren</c> adds its sub-warehouses; <c>Search</c> is part
/// of the card's code or name.
/// </summary>
public sealed record GetWarehouseStockQuery(Guid WarehouseId, bool IncludeChildren, Guid? ShelfId, string? Search, PageRequest Page)
    : IQuery<WarehouseStockPage>;
