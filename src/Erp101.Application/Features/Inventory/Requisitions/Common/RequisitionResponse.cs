using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Requisitions.Common;

/// <summary>One requisition with its lines. <see cref="Version"/> is sent as the ETag and covers the lines.</summary>
public sealed record RequisitionResponse(
    Guid Id,
    string Number,
    RequisitionOrigin Origin,
    Guid? DepartmentId,
    string Requester,
    Guid? ProjectId,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    RequisitionStatus Status,
    bool Overdue,
    string Notes,
    DateOnly? DeliveredAt,
    IReadOnlyList<RequisitionLineResponse> Lines,
    DateTimeOffset CreatedAt,
    uint Version);
