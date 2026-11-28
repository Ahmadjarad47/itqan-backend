using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Warehouses.Common;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetWarehousesFull;

/// <summary><c>GET warehouses?view=full</c>: the hierarchy depth first as in the list, each item what <c>GET warehouses/{id}</c> returns (shelves and version).</summary>
public sealed record GetWarehousesFullQuery : IQuery<IReadOnlyList<WarehouseResponse>>;
