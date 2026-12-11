using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasksFull;

internal sealed class GetTasksFullQueryHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetTasksFullQuery, TasksFullResponse>
{
    // One snapshot for the whole read: the page and the children loaded by split queries (and the total) come from the same data,
    // even while rows are added (a parent once came back without its children, a 500 under load).
    public async ValueTask<Result<TasksFullResponse>> Handle(GetTasksFullQuery query, CancellationToken cancellationToken) =>
        await unitOfWork.InSnapshotAsync(token => RunAsync(query, token), cancellationToken);

    private async Task<Result<TasksFullResponse>> RunAsync(GetTasksFullQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var page = query.Filter.Page;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var (counts, filtered) = await TaskFilter.ScopeAsync(db, query.Filter, today, cancellationToken);

        var total = await filtered.CountAsync(cancellationToken);
        var rows = await filtered
            .Include(t => t.Progress)
            .Include(t => t.History)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Number)
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken);

        var items = await TaskView.BuildManyAsync(db, rows, caller.Value.Id, today, cancellationToken); // names and unread counts of every row read once
        return new TasksFullResponse(counts, new PagedList<TaskResponse>(items, Math.Max(page.Page, 1), page.Take, total));
    }
}
