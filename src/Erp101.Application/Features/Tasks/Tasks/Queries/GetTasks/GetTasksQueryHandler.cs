using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

internal sealed class GetTasksQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetTasksQuery, TasksResponse>
{
    public async ValueTask<Result<TasksResponse>> Handle(GetTasksQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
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

        var total = await filtered.CountAsync(cancellationToken);
        var page = await filtered
            .Include(t => t.Progress)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Number)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var lookups = await TaskLookups.LoadAsync(db, page, caller.Value.Id, cancellationToken);
        var items = page.Select(t => TaskView.ToListItem(t, lookups, today)).ToList();
        return new TasksResponse(counts, new PagedList<TaskListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total));
    }
}
