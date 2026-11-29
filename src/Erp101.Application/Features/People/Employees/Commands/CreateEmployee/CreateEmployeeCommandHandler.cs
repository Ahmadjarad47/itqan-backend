using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Employees.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Commands.CreateEmployee;

internal sealed class CreateEmployeeCommandHandler(UserManager<Employee> users, IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access)
    : ICommandHandler<CreateEmployeeCommand, EmployeeResponse>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result<EmployeeResponse>> Handle(CreateEmployeeCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<EmployeeResponse>> RunAsync(CreateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var references = await EmployeeChecks.ReferencesExistAsync(locks, command.DepartmentId, command.RoleId, cancellationToken);
        if (references.IsFailure)
        {
            return references.Error;
        }

        var allowed = await PrivilegeGuard.EnsureCoversRoleAsync(db, user, access, command.RoleId, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error; // R12
        }

        var normalized = users.NormalizeEmail(command.Email.Trim());
        if (await db.Employees.AnyAsync(e => e.NormalizedEmail == normalized, cancellationToken))
        {
            return EmployeeErrors.EmailTaken; // R6
        }

        var employee = Employee.Create(command.Name, command.Title, command.Email, normalized, command.DepartmentId, command.RoleId);
        var password = await Passwords.SetAsync(users, employee, command.Password);
        if (password.IsFailure)
        {
            return password.Error;
        }

        employee.PasswordSetByAdministrator();
        db.Employees.Add(employee);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return employee.ToResponse();
    }
}
