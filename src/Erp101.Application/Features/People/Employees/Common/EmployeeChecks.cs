using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Common;

/// <summary>Checks that need the database, shared by several employee commands.</summary>
internal static class EmployeeChecks
{
    public static async Task<Result> ReferencesExistAsync(IApplicationDbContext db, Guid departmentId, Guid roleId, CancellationToken cancellationToken)
    {
        if (!await db.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken))
        {
            return EmployeeErrors.DepartmentNotFound;
        }

        return await db.Roles.AnyAsync(r => r.Id == roleId, cancellationToken)
            ? Result.Success()
            : EmployeeErrors.RoleNotFound;
    }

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
