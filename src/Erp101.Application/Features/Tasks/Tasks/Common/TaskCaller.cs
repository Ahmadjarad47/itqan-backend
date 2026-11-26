using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.Common;
using Erp101.Domain.People;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>Who is acting: their id, and whether they hold <c>tasks.manage</c> (spec 07 §3).</summary>
internal sealed record TaskCaller(Guid Id, bool CanManage)
{
    public static async Task<Result<TaskCaller>> ResolveAsync(IUserContext user, IAccessService access, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } id)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        var current = await access.GetAsync(id, cancellationToken);
        return new TaskCaller(id, current?.Has(Permissions.TasksManage) ?? false);
    }

    /// <summary>§3: the assignee, or anyone who manages tasks, may read the task and its chat.</summary>
    public bool CanRead(Guid assigneeId) => CanManage || Id == assigneeId;
}
