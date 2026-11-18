using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.CreateRequisition;

/// <summary>Q1, Q2. A paper requisition carries its form's <paramref name="Number"/>; a system one is numbered by the server.</summary>
public sealed record CreateRequisitionCommand(
    RequisitionOrigin Origin,
    string? Number,
    Guid? DepartmentId,
    string Requester,
    Guid? ProjectId,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    string Notes,
    IReadOnlyList<RequisitionLineInput> Lines) : ICommand<RequisitionResponse>;
