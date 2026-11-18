using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Requisitions.Common;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.UpdateRequisition;

/// <summary>Q5: only while new or preparing. The lines are replaced as a whole; the number and origin never change.</summary>
public sealed record UpdateRequisitionCommand(
    Guid Id,
    Guid? DepartmentId,
    string Requester,
    Guid? ProjectId,
    DateOnly RequestDate,
    DateOnly DueDate,
    Guid? WarehouseId,
    string Notes,
    IReadOnlyList<RequisitionLineInput> Lines,
    uint ExpectedVersion) : ICommand<RequisitionResponse>;
