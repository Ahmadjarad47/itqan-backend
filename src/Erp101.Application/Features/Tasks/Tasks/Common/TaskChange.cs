using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>
/// The shared shape of every change to a task: who is calling, load it with its progress and history, check the actor and the
/// client's version, run the change, save, and answer with the whole task. A failed change saves nothing.
/// </summary>
internal static class TaskChange
{
    public static async ValueTask<Result<TaskResponse>> ApplyAsync(
        IApplicationDbContext db,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        IUserContext user,
        IAccessService access,
        Guid id,
        uint expectedVersion,
        TaskActor actor,
        Func<WorkTask, TaskCaller, DateOnly, DateTimeOffset, ValueTask<Result>> change,
        CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync<Result<TaskResponse>>(token => RunAsync(db, unitOfWork, time, user, access, id, expectedVersion, actor, change, token), cancellationToken);

    // In a transaction: completing an operation's task consumes stock, which takes the cards' locks (StockLoader).
    private static async Task<Result<TaskResponse>> RunAsync(
        IApplicationDbContext db,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        IUserContext user,
        IAccessService access,
        Guid id,
        uint expectedVersion,
        TaskActor actor,
        Func<WorkTask, TaskCaller, DateOnly, DateTimeOffset, ValueTask<Result>> change,
        CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller.Error;
        }

        var task = await TaskLoader.LoadAsync(db, id, forChange: true, cancellationToken);
        if (task is null)
        {
            return TaskErrors.NotFound;
        }

        if (actor == TaskActor.Assignee && task.AssigneeId != caller.Value.Id)
        {
            return TaskErrors.NotAssignee;
        }

        if (actor == TaskActor.Assignee && task.Archived)
        {
            return TaskErrors.Archived; // completing it would still consume stock
        }

        if (!task.HasVersion(expectedVersion))
        {
            return Error.StaleVersion;
        }

        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var changed = await change(task, caller.Value, today, now);
        if (changed.IsFailure)
        {
            return changed.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await TaskView.BuildAsync(db, task, caller.Value.Id, today, cancellationToken);
    }
}
