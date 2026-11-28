using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Application.Features.Tasks.Tasks.Queries.GetTasks;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTasksFull;

internal sealed class GetTasksFullQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetTasksFullQuery, TasksFullResponse>
{
    public async ValueTask<Result<TasksFullResponse>> Handle(GetTasksFullQuery query, CancellationToken cancellationToken)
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
