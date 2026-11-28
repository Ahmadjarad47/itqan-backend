using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

/// <summary>The counts and the filtered set of the manager's task list, shared by the list and by <c>view=full</c>.</summary>
internal static class TaskFilter
{
    public static async Task<(TaskCounts Counts, IQueryable<WorkTask> Filtered)> ScopeAsync(
        IApplicationDbContext db, GetTasksQuery query, DateOnly today, CancellationToken cancellationToken)
    {
        var scoped = db.Tasks.AsNoTracking().Where(t =>
            (query.AssigneeId == null || t.AssigneeId == query.AssigneeId)
            && (query.DepartmentId == null || t.DepartmentId == query.DepartmentId)
            && (query.ProjectId == null || t.ProjectId == query.ProjectId)
            && (query.NodeId == null || t.NodeId == query.NodeId)
            && (query.Kind == null || t.Kind == query.Kind));

        var active = scoped.Where(t => !t.Archived);
        var counts = new TaskCounts(
            await active.CountAsync(cancellationToken),
            await active.CountAsync(t => t.Status == WorkTaskStatus.Sent, cancellationToken),
            await active.CountAsync(t => t.Status == WorkTaskStatus.Accepted, cancellationToken),
            await active.CountAsync(t => t.Status == WorkTaskStatus.Rejected, cancellationToken),
            await active.CountAsync(t => t.Status == WorkTaskStatus.Active, cancellationToken),
            await active.CountAsync(t => t.Status == WorkTaskStatus.Completed, cancellationToken),
            await active.CountAsync(t => t.Status != WorkTaskStatus.Completed && t.EndDate < today, cancellationToken),
            await scoped.CountAsync(t => t.Archived, cancellationToken));

        var filtered = scoped.Where(t => t.Archived == query.Archived);
        if (query.Status is { } status)
        {
            filtered = filtered.Where(t => t.Status == status);
        }

        if (query.OverdueOnly)
        {
            filtered = filtered.Where(t => t.Status != WorkTaskStatus.Completed && t.EndDate < today);
        }

        return (counts, filtered);
    }
}
