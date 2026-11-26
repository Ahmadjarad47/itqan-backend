using Erp101.Domain.Procurement;

namespace Erp101.Domain.Tasks;

/// <summary>What a manager fills in to send a task. The links must match the kind (checked by the task).</summary>
public sealed record TaskPlan(
    WorkTaskKind Kind,
    Guid? ProjectId,
    Guid? NodeId,
    Guid? OperationId,
    Guid? PurchaseId,
    PurchaseStageKey? PurchaseStage,
    string Title,
    string Description,
    Guid DepartmentId,
    Guid AssigneeId,
    DateOnly Start,
    DateOnly End,
    string Notes,
    decimal TargetQuantity);
