using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>One row of a task list. <paramref name="Title"/> and <paramref name="Context"/> are display lines; <paramref name="Unread"/> counts the caller's unread chat messages.</summary>
public sealed record TaskListItem(
    Guid Id,
    string Number,
    WorkTaskKind Kind,
    string Title,
    string Context,
    Guid? ProjectId,
    string? ProjectCode,
    Guid? NodeId,
    Guid? OperationId,
    Guid? PurchaseId,
    PurchaseStageKey? PurchaseStage,
    Guid DepartmentId,
    string DepartmentName,
    Guid AssigneeId,
    string AssigneeName,
    DateOnly StartDate,
    DateOnly EndDate,
    WorkTaskStatus Status,
    bool Archived,
    bool SeenByAssignee,
    TaskRejectReason? RejectReason,
    decimal TargetQuantity,
    decimal CompletedQuantity,
    decimal Progress,
    bool Overdue,
    int Unread,
    DateTimeOffset CreatedAt);
