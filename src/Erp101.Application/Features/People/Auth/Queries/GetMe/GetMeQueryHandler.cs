using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Queries.GetMe;

internal sealed class GetMeQueryHandler(IApplicationDbContext db, IUserContext user) : IQueryHandler<GetMeQuery, MeResponse>
{
    public async ValueTask<Result<MeResponse>> Handle(GetMeQuery query, CancellationToken cancellationToken)
    {
        var row = await (
            from e in db.Employees.AsNoTracking()
            join d in db.Departments on e.DepartmentId equals d.Id
            join r in db.Roles on e.RoleId equals r.Id
            where e.Id == user.UserId
            select new { Employee = e, DepartmentName = d.Name, Role = r }).SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return EmployeeErrors.NotFound;
        }

        return new MeResponse(
            row.Employee.Id,
            row.Employee.Name,
            row.Employee.Title,
            row.Employee.Email!,
            new MeDepartment(row.Employee.DepartmentId, row.DepartmentName),
            new MeRole(row.Role.Id, row.Role.Name, row.Role.Color, row.Role.IsAdministrator),
            row.Role.EffectivePermissions,
            row.Employee.MustChangePassword);
    }
}
