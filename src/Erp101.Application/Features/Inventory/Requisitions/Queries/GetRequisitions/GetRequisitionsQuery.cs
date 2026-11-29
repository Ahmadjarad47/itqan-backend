using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

/// <summary>
/// <paramref name="Search"/> matches the number, the requester or the department's name. <paramref name="OpenOnly"/> keeps new, preparing and ready; <paramref name="OverdueOnly"/> keeps
/// the open ones past their due date (Q8). The counts follow the warehouse and project filters only.
/// </summary>
public sealed record GetRequisitionsQuery(
    RequisitionStatus? Status,
    bool OpenOnly,
    bool OverdueOnly,
    Guid? WarehouseId,
    Guid? ProjectId,
    string? Search,
    RequisitionSort Sort,
    PageRequest Page) : IQuery<RequisitionsResponse>;
