using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;

namespace Erp101.Api.Endpoints.Tasks.Tasks.CreateTask;

public sealed record CreateTaskRequest(
    WorkTaskKind Kind,
    Guid? ProjectId,
    Guid? NodeId,
    Guid? OperationId,
    PurchaseStageKey? PurchaseStage,
    string? Title,
    string? Description,
    Guid DepartmentId,
    Guid AssigneeId,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Notes,
    decimal? TargetQuantity);
