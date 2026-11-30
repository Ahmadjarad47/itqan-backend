using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasks;

internal sealed class GetMyTasksQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetMyTasksQuery, IReadOnlyList<TaskListItem>>
{
    public async ValueTask<Result<IReadOnlyList<TaskListItem>>> Handle(GetMyTasksQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var tasks = await db.Tasks.AsNoTracking()
            .Include(t => t.Progress)
            .Where(t => t.AssigneeId == caller.Value.Id && !t.Archived)
            .Where(t => !query.OpenOnly || t.Status != WorkTaskStatus.Completed)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Number)
            .ToListAsync(cancellationToken);

        var lookups = await TaskLookups.LoadAsync(db, tasks, caller.Value.Id, cancellationToken);
        return tasks.Select(t => TaskView.ToListItem(t, lookups, today)).ToList();
    }
}
