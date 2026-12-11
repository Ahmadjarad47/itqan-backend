using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;

internal sealed class GetTasksQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetTasksQuery, TasksResponse>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<TasksResponse>> Handle(GetTasksQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<TasksResponse>> RunAsync(GetTasksQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var (counts, filtered) = await TaskFilter.ScopeAsync(db, query, today, cancellationToken);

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
