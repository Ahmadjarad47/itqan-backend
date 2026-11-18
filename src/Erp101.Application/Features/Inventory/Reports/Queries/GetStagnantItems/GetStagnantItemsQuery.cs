using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetStagnantItems;

/// <summary>T1: cards on hand with no issue, consumption or write-off for at least <paramref name="Days"/> days.</summary>
public sealed record GetStagnantItemsQuery(Guid? WarehouseId, int Days) : IQuery<IReadOnlyList<StagnantItem>>;
