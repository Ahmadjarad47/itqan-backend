using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Requisitions.Queries.GetRequisitions;

public sealed record RequisitionListItem(
    Guid Id,
    string Number,
    RequisitionOrigin Origin,
    Guid? DepartmentId,
    string? DepartmentName,
    string Requester,
    Guid? ProjectId,
    string? ProjectCode,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    RequisitionStatus Status,
    int LineCount,
    bool Overdue,
    DateOnly? DeliveredAt);
