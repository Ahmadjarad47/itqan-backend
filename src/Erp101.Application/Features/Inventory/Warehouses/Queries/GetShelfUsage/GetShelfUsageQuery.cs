using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Warehouses.Queries.GetShelfUsage;

public sealed record GetShelfUsageQuery(Guid WarehouseId) : IQuery<IReadOnlyList<ShelfUsage>>;
