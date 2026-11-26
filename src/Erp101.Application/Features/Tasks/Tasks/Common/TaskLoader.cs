using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

internal static class TaskLoader
{
    /// <summary>The task with its progress and history; tracked when <paramref name="forChange"/> is true.</summary>
    public static Task<WorkTask?> LoadAsync(IApplicationDbContext db, Guid id, bool forChange, CancellationToken cancellationToken)
    {
        var tasks = forChange ? db.Tasks : db.Tasks.AsNoTracking();
        return tasks.Include(t => t.Progress).Include(t => t.History).SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
    }
}
