using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

internal static class TaskView
{
    /// <summary>The full response for one task, as seen by <paramref name="callerId"/> (their unread chat count).</summary>
    public static async Task<TaskResponse> BuildAsync(
        IApplicationDbContext db, WorkTask t, Guid callerId, DateOnly today, CancellationToken cancellationToken) =>
        (await BuildManyAsync(db, [t], callerId, today, cancellationToken))[0];

    /// <summary>The same response for several tasks (with their progress and history loaded); names and unread counts are read once for all of them.</summary>
    public static async Task<IReadOnlyList<TaskResponse>> BuildManyAsync(
        IApplicationDbContext db, IReadOnlyCollection<WorkTask> tasks, Guid callerId, DateOnly today, CancellationToken cancellationToken)
    {
        var lookups = await TaskLookups.LoadAsync(db, tasks, callerId, cancellationToken);
        return [.. tasks.Select(t => Build(t, lookups, today))];
    }

    private static TaskResponse Build(WorkTask t, TaskLookups lookups, DateOnly today)
    {
        var node = lookups.Node(t.NodeId);
        return new TaskResponse(
            t.Id, t.Number, t.Kind, lookups.Title(t), lookups.Context(t), t.Description, t.ProjectId, lookups.ProjectCode(t.ProjectId),
            t.NodeId, node?.Code, node?.Name, t.OperationId, lookups.OperationSequence(t.OperationId), t.PurchaseId, lookups.PurchaseNumber(t.PurchaseId),
            t.PurchaseStage, t.CreatedById, lookups.Employee(t.CreatedById), t.DepartmentId, lookups.Department(t.DepartmentId), t.AssigneeId,
            lookups.Employee(t.AssigneeId) ?? string.Empty, t.StartDate, t.EndDate, t.Notes, t.Status, t.Archived, t.SeenByAssignee, t.RejectReason,
            t.RejectNote, t.TargetQuantity, t.CompletedQuantity, t.ProgressPercent, t.IsOverdueOn(today), lookups.Unread(t.Id),
            [.. t.Progress.OrderBy(p => p.At).Select(p => new TaskProgressResponse(p.Id, p.At, p.CompletedQuantity, p.QualityOk, p.Note))],
            [.. t.History.OrderBy(e => e.At).ThenBy(e => e.Id).Select(e => new TaskEventResponse(e.Id, e.Status, e.At, e.ById, lookups.Employee(e.ById), e.Note))],
            t.CreatedAt, t.Version);
    }

    public static TaskListItem ToListItem(WorkTask t, TaskLookups lookups, DateOnly today) => new(
        t.Id, t.Number, t.Kind, lookups.Title(t), lookups.Context(t), t.ProjectId, lookups.ProjectCode(t.ProjectId), t.NodeId, t.OperationId, t.PurchaseId,
        t.PurchaseStage, t.DepartmentId, lookups.Department(t.DepartmentId), t.AssigneeId, lookups.Employee(t.AssigneeId) ?? string.Empty, t.StartDate,
        t.EndDate, t.Status, t.Archived, t.SeenByAssignee, t.RejectReason, t.TargetQuantity, t.CompletedQuantity, t.ProgressPercent, t.IsOverdueOn(today),
        lookups.Unread(t.Id), t.CreatedAt);
}
