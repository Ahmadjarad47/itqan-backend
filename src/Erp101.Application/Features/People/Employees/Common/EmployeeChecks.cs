using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Common;

/// <summary>Checks that need the database, shared by several employee commands.</summary>
internal static class EmployeeChecks
{
    /// <summary>The department and role exist, and are held until the employee is saved.</summary>
    public static async Task<Result> ReferencesExistAsync(IDbLocks locks, Guid departmentId, Guid roleId, CancellationToken cancellationToken)
    {
        if (!await locks.LockRowAsync<Department>(departmentId, RowLock.Share, cancellationToken))
        {
            return EmployeeErrors.DepartmentNotFound;
        }

        return await locks.LockRowAsync<Role>(roleId, RowLock.Share, cancellationToken)
            ? Result.Success()
            : EmployeeErrors.RoleNotFound;
    }

    /// <summary>Every change that can remove an administrator takes this lock before counting the others.</summary>
    public const string AdministratorsLock = "people:administrators";

    /// <summary>R4 with the database facts the domain rule needs.</summary>
    public static async Task<Result> EnsureNotLastAdministratorAsync(
        IApplicationDbContext db, Employee employee, Guid newRoleId, bool staysActive, CancellationToken cancellationToken)
    {
        var adminRoleId = await db.Roles.Where(r => r.IsAdministrator).Select(r => (Guid?)r.Id).SingleOrDefaultAsync(cancellationToken);
        var others = await db.Employees.CountAsync(
            e => e.RoleId == adminRoleId && e.IsActive && e.Id != employee.Id, cancellationToken);

        return employee.EnsureNotLastAdministrator(
            isAdministratorNow: employee.RoleId == adminRoleId,
            staysAdministrator: newRoleId == adminRoleId,
            staysActive: staysActive,
            otherActiveAdministrators: others);
    }
}
