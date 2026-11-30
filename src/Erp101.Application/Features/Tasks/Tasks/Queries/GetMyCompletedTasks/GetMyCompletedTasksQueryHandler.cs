using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyCompletedTasks;

internal sealed class GetMyCompletedTasksQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetMyCompletedTasksQuery, PagedList<TaskResponse>>
{
    public async ValueTask<Result<PagedList<TaskResponse>>> Handle(GetMyCompletedTasksQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var completed = db.Tasks.AsNoTracking()
            .Where(t => t.AssigneeId == caller.Value.Id && !t.Archived && t.Status == WorkTaskStatus.Completed); // only the caller's own

        var total = await completed.CountAsync(cancellationToken);
        var rows = await completed
            .Include(t => t.Progress)
            .Include(t => t.History)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Number)
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var items = await TaskView.BuildManyAsync(db, rows, caller.Value.Id, today, cancellationToken);
        return new PagedList<TaskResponse>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
