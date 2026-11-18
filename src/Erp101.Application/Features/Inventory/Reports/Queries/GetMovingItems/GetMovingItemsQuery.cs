using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetMovingItems;

/// <summary>T2: the cards with the most movements in the last <paramref name="Days"/> days, at most <paramref name="Limit"/>.</summary>
public sealed record GetMovingItemsQuery(Guid? WarehouseId, int Days, int Limit) : IQuery<IReadOnlyList<MovingItem>>;
