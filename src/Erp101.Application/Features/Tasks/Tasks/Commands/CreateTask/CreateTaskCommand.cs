using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Commands.CreateTask;

/// <summary>
/// T1, T3. <b>operation</b>: <paramref name="OperationId"/> of an uncompleted operation (the component and project follow from it; the target
/// defaults to the lot size). <b>purchase</b>: <paramref name="NodeId"/> of a component with a request and a stage not yet done. <b>custom</b>: a
/// title, optionally for a component or a project. <paramref name="TargetQuantity"/> defaults to the lot size (operation) or 1.
/// </summary>
public sealed record CreateTaskCommand(
    WorkTaskKind Kind,
    Guid? ProjectId,
    Guid? NodeId,
    Guid? OperationId,
    PurchaseStageKey? PurchaseStage,
    string Title,
    string Description,
    Guid DepartmentId,
    Guid AssigneeId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Notes,
    decimal? TargetQuantity) : ICommand<TaskResponse>;
