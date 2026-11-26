using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Chat.Common;

internal static class TaskChatAccess
{
    /// <summary>§3: the chat of a task is open to its assignee and to anyone who manages tasks. 404 when the task is gone.</summary>
    public static async Task<Result<TaskCaller>> CallerAsync(
        IApplicationDbContext db, IUserContext user, IAccessService access, Guid taskId, CancellationToken cancellationToken)
    {
        var caller = await TaskCaller.ResolveAsync(user, access, cancellationToken);
        if (caller.IsFailure)
        {
            return caller;
        }

        var assigneeId = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(t => (Guid?)t.AssigneeId).SingleOrDefaultAsync(cancellationToken);
        if (assigneeId is null)
        {
            return TaskErrors.NotFound;
        }

        return caller.Value.CanRead(assigneeId.Value) ? caller : TaskErrors.NotAssignee;
    }
}
