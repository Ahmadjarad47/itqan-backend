using Erp101.Application.Features.Inventory.Requisitions.Common;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.UpdateRequisition;

public sealed record UpdateRequisitionRequest(
    Guid? DepartmentId,
    string? Requester,
    Guid? ProjectId,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    string? Notes,
    IReadOnlyList<RequisitionLineInput> Lines);
