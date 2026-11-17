using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Common;

internal static class WorkstationChecks
{
    /// <summary>R13 (code unique) and the department must exist. <paramref name="exceptId"/> is the station being edited.</summary>
    public static async Task<Result> CanSaveAsync(
        IApplicationDbContext db, string code, Guid departmentId, Guid? exceptId, CancellationToken cancellationToken)
    {
        if (await db.Workstations.AnyAsync(w => w.Code == code && w.Id != exceptId, cancellationToken))
        {
            return WorkstationErrors.CodeTaken;
        }

        return await db.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken)
            ? Result.Success()
            : WorkstationErrors.DepartmentNotFound;
    }
}
