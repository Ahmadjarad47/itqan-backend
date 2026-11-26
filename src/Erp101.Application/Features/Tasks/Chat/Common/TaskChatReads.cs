using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Chat.Common;

internal static class TaskChatReads
{
    /// <summary>T9: moves the person's read marker for the task to <paramref name="at"/> (creating it); it never moves back. The caller saves.</summary>
    public static async Task MarkAsync(IApplicationDbContext db, Guid taskId, Guid employeeId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var marker = await db.TaskChatReads.SingleOrDefaultAsync(r => r.TaskId == taskId && r.EmployeeId == employeeId, cancellationToken);
        if (marker is null)
        {
            db.TaskChatReads.Add(new TaskChatRead(taskId, employeeId, at));
        }
        else
        {
            marker.MarkReadAt(at);
        }
    }
}
