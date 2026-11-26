using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetTaskById;

internal sealed class GetTaskByIdQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetTaskByIdQuery, TaskResponse>
{
    public async ValueTask<Result<TaskResponse>> Handle(GetTaskByIdQuery query, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var task = await TaskLoader.LoadAsync(db, query.Id, forChange: false, cancellationToken);
        if (task is null)
        {
            return TaskErrors.NotFound;
        }

        return caller.Value.CanRead(task.AssigneeId)
            ? await TaskView.BuildAsync(db, task, caller.Value.Id, DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime), cancellationToken)
            : TaskErrors.NotAssignee;
    }
}
