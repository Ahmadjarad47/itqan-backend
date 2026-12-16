using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Common;

internal static class WorkstationChecks
{
    /// <summary>
    /// R13 (code unique), the name unique within its line (case and spaces ignored; stations under no line are one group), and the department
    /// and the line (when given) must exist. <paramref name="exceptId"/> is the station being edited.
    /// </summary>
    public static async Task<Result> CanSaveAsync(
        IApplicationDbContext db, string code, string name, Guid? departmentId, Guid? lineId, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (await db.Workstations.AnyAsync(w => w.Code == code && w.Id != exceptId, cancellationToken))
        {
            return WorkstationErrors.CodeTaken;
        }

        var siblings = await db.Workstations.AsNoTracking().Where(w => w.LineId == lineId && w.Id != exceptId).Select(w => w.Name).ToListAsync(cancellationToken);
        if (siblings.Exists(n => string.Equals(n.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return WorkstationErrors.NameTaken;
        }

        if (departmentId is { } department && !await db.Departments.AnyAsync(d => d.Id == department, cancellationToken))
        {
            return WorkstationErrors.DepartmentNotFound;
        }

        return lineId is { } line && !await db.Lines.AnyAsync(l => l.Id == line, cancellationToken)
            ? WorkstationErrors.LineNotFound // L1
            : Result.Success();
    }
}
