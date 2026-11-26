using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>
/// A task with its progress and history and the computed values (spec 07 §4). <see cref="Version"/> is the ETag and covers the
/// progress and history; the chat is separate and does not change it.
/// </summary>
public sealed record TaskResponse(
    Guid Id,
    string Number,
    WorkTaskKind Kind,
    string Title,
    string Context,
    string Description,
    Guid? ProjectId,
    string? ProjectCode,
    Guid? NodeId,
    string? NodeCode,
    string? NodeName,
    Guid? OperationId,
    int? OperationSequence,
    Guid? PurchaseId,
    string? PurchaseNumber,
    PurchaseStageKey? PurchaseStage,
    Guid? CreatedById,
    string? CreatedByName,
    Guid DepartmentId,
    string DepartmentName,
    Guid AssigneeId,
    string AssigneeName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Notes,
    WorkTaskStatus Status,
    bool Archived,
    bool SeenByAssignee,
    TaskRejectReason? RejectReason,
    string RejectNote,
    decimal TargetQuantity,
    decimal CompletedQuantity,
    decimal Progress,
    bool Overdue,
    int Unread,
    IReadOnlyList<TaskProgressResponse> ProgressEntries,
    IReadOnlyList<TaskEventResponse> History,
    DateTimeOffset CreatedAt,
    uint Version);
