using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

internal static class TaskChecks
{
    /// <summary>T3, T5: the department and the assignee exist, and the assignee belongs to the department.</summary>
    public static async Task<Result> AssigneeInDepartmentAsync(IApplicationDbContext db, Guid departmentId, Guid assigneeId, CancellationToken cancellationToken)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken))
        {
            return TaskErrors.DepartmentNotFound;
        }

        var assignee = await db.Employees.AsNoTracking().Where(e => e.Id == assigneeId && e.IsActive).Select(e => new { e.DepartmentId }).SingleOrDefaultAsync(cancellationToken);
        if (assignee is null)
        {
            return TaskErrors.AssigneeNotFound;
        }

        return assignee.DepartmentId == departmentId ? Result.Success() : TaskErrors.AssigneeNotInDepartment;
    }

    /// <summary>T1: TSK-&lt;year&gt;-&lt;NNN&gt;, one after the year's highest.</summary>
    /// <remarks>From the year's counter (number_counters), floored at the highest number in the table: tasks made at the same moment get
    /// different numbers instead of failing as duplicates.</remarks>
    public static async Task<string> NextNumberAsync(IApplicationDbContext db, INumberSequence sequence, int year, CancellationToken cancellationToken)
    {
        var prefix = TaskNumbers.Prefix(year);
        var numbers = await db.Tasks.IgnoreQueryFilters().Where(t => t.Number.StartsWith(prefix)).Select(t => t.Number).ToListAsync(cancellationToken);
        var next = await sequence.NextAsync(prefix.TrimEnd('-'), TaskNumbers.Highest(year, numbers), cancellationToken);
        return TaskNumbers.Format(year, next);
    }
}
