using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetCriticalItems;

/// <summary>T3: cards empty, below their minimum or above their maximum.</summary>
public sealed record GetCriticalItemsQuery(Guid? WarehouseId) : IQuery<IReadOnlyList<CriticalItem>>;
