using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;

namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

/// <summary>
/// One page of the warehouse supply requests. <paramref name="Search"/> matches the number, the title or the card's code or name;
/// <paramref name="WarehouseId"/> includes sub-warehouses. The counts and totals cover every supply request, whatever the filters.
/// </summary>
public sealed record GetSupplyRequestsQuery(
    SupplySegment Segment,
    string? Search,
    Guid? WarehouseId,
    Guid? MaterialId,
    SupplyRequestSort Sort,
    PageRequest Page) : IQuery<SupplyRequestPage>;
