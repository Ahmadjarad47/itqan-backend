using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Api.Endpoints.Inventory.Requisitions.CreateRequisition;

/// <summary><see cref="Number"/> only for paper requisitions; system ones are numbered by the server.</summary>
public sealed record CreateRequisitionRequest(
    RequisitionOrigin Origin,
    string? Number,
    Guid? DepartmentId,
    string? Requester,
    Guid? ProjectId,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    string? Notes,
    IReadOnlyList<RequisitionLineInput> Lines);
