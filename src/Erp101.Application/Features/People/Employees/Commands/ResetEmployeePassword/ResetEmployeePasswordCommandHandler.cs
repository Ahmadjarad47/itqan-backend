using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Employees.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Commands.ResetEmployeePassword;

internal sealed class ResetEmployeePasswordCommandHandler(
    UserManager<Employee> users,
    IApplicationDbContext db,
    IUnitOfWork unitOfWork,
    ITokenService tokens,
    IUserContext user,
    IAccessService access,
    ILoginThrottle throttle) : ICommandHandler<ResetEmployeePasswordCommand, EmployeeResponse>
{
    public async ValueTask<Result<EmployeeResponse>> Handle(ResetEmployeePasswordCommand command, CancellationToken cancellationToken)
    {
        if (command.Id == user.UserId)
        {
            return EmployeeErrors.CannotResetOwnPassword; // it would skip proving the current password
        }

        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == command.Id, cancellationToken);
        if (employee is null)
        {
            return EmployeeErrors.NotFound;
        }

        var allowed = await PrivilegeGuard.EnsureCoversRoleAsync(db, user, access, employee.RoleId, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error; // R12
        }

        var set = await Passwords.SetAsync(users, employee, command.NewPassword);
        if (set.IsFailure)
        {
            return set.Error;
        }

        employee.PasswordSetByAdministrator();
        employee.LockoutEnd = null;
        employee.AccessFailedCount = 0;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Committed: these run even if the client has gone. The new stamp already refuses every older token.
        await tokens.RevokeAllAsync(employee.Id, CancellationToken.None);
        await access.InvalidateAsync(employee.Id, CancellationToken.None);
        await throttle.ClearAsync(employee.NormalizedEmail!, CancellationToken.None); // the new password can be used at once
        return employee.ToResponse();
    }
}
