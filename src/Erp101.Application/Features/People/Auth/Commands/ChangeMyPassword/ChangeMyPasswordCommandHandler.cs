using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;
using Erp101.Application.Features.People.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Commands.ChangeMyPassword;

internal sealed class ChangeMyPasswordCommandHandler(
    UserManager<Employee> users,
    IApplicationDbContext db,
    IUnitOfWork unitOfWork,
    IUserContext user,
    ITokenService tokens,
    IAccessService access) : ICommandHandler<ChangeMyPasswordCommand, SessionResult>
{
    public async ValueTask<Result<SessionResult>> Handle(ChangeMyPasswordCommand command, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == user.UserId, cancellationToken);
        if (employee is null)
        {
            return EmployeeErrors.NotFound;
        }

        if (!await users.CheckPasswordAsync(employee, command.CurrentPassword))
        {
            return AuthErrors.WrongCurrentPassword;
        }

        var set = await Passwords.SetAsync(users, employee, command.NewPassword);
        if (set.IsFailure)
        {
            return set.Error;
        }

        employee.PasswordChangedByOwner();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await tokens.RevokeAllAsync(employee.Id, cancellationToken);
        await access.InvalidateAsync(employee.Id, cancellationToken);
        return new SessionResult(await tokens.IssueAsync(employee, cancellationToken), MustChangePassword: false);
    }
}
