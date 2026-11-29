using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Employees.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Commands.UpdateEmployee;

internal sealed class UpdateEmployeeCommandHandler(
    UserManager<Employee> users,
    IApplicationDbContext db,
    IUnitOfWork unitOfWork,
    IUserContext user,
    IAccessService access) : ICommandHandler<UpdateEmployeeCommand, EmployeeResponse>
{
    public async ValueTask<Result<EmployeeResponse>> Handle(UpdateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == command.Id, cancellationToken);
        if (employee is null)
        {
            return EmployeeErrors.NotFound;
        }

        if (!employee.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var allowed = await PrivilegeGuard.EnsureCoversRoleAsync(db, user, access, employee.RoleId, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error; // R12
        }

        var references = await EmployeeChecks.ReferencesExistAsync(db, command.DepartmentId, command.RoleId, cancellationToken);
        if (references.IsFailure)
        {
            return references.Error;
        }

        var normalized = users.NormalizeEmail(command.Email.Trim());
        if (await db.Employees.AnyAsync(e => e.NormalizedEmail == normalized && e.Id != command.Id, cancellationToken))
        {
            return EmployeeErrors.EmailTaken; // R6
        }

        var roleChanged = command.RoleId != employee.RoleId;
        if (roleChanged)
        {
            var grant = await PrivilegeGuard.EnsureCoversRoleAsync(db, user, access, command.RoleId, cancellationToken);
            if (grant.IsFailure)
            {
                return grant.Error; // R12
            }

            var lastAdmin = await EmployeeChecks.EnsureNotLastAdministratorAsync(db, employee, command.RoleId, staysActive: true, cancellationToken);
            if (lastAdmin.IsFailure)
            {
                return lastAdmin.Error; // R4
            }
        }

        employee.UpdateProfile(command.Name, command.Title, command.Email, normalized, command.DepartmentId);
        employee.ChangeRole(command.RoleId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (roleChanged)
        {
            await access.InvalidateAsync(employee.Id, cancellationToken);
        }

        return employee.ToResponse();
    }
}
