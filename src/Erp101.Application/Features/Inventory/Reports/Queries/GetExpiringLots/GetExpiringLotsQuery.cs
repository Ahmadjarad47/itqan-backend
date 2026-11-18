using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetExpiringLots;

/// <summary>T4: batches still on hand that expire within <paramref name="Days"/> days, or already expired.</summary>
public sealed record GetExpiringLotsQuery(Guid? WarehouseId, int Days) : IQuery<IReadOnlyList<ExpiringLot>>;
