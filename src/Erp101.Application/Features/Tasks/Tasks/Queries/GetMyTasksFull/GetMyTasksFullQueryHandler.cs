using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetMyTasksFull;

internal sealed class GetMyTasksFullQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetMyTasksFullQuery, IReadOnlyList<TaskResponse>>
{
    public async ValueTask<Result<IReadOnlyList<TaskResponse>>> Handle(GetMyTasksFullQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var tasks = await db.Tasks.AsNoTracking()
            .Include(t => t.Progress)
            .Include(t => t.History)
            .Where(t => t.AssigneeId == caller.Value.Id && !t.Archived) // only the caller's own tasks
            .Where(t => !query.OpenOnly || t.Status != WorkTaskStatus.Completed)
            .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Number)
            .ToListAsync(cancellationToken);

        return Result.Success(await TaskView.BuildManyAsync(db, tasks, caller.Value.Id, today, cancellationToken));
    }
}
