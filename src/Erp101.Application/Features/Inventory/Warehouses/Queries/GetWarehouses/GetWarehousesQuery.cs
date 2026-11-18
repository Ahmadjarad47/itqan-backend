using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehouses;

/// <summary>The hierarchy, depth first: each main warehouse followed by its sub-warehouses.</summary>
public sealed record GetWarehousesQuery : IQuery<IReadOnlyList<WarehouseListItem>>;
