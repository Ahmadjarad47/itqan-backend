using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Commands.Login;

internal sealed class LoginCommandHandler(UserManager<Employee> users, IApplicationDbContext db, ITokenService tokens)
    : ICommandHandler<LoginCommand, SessionResult>
{
    public async ValueTask<Result<SessionResult>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var normalized = users.NormalizeEmail(command.Email.Trim());
        var employee = await db.Employees.SingleOrDefaultAsync(e => e.NormalizedEmail == normalized, cancellationToken);

        // R10 and "reveal nothing": unknown email and inactive employee look the same.
        if (employee is null || !employee.IsActive)
        {
            return AuthErrors.InvalidCredentials;
        }

        if (await users.IsLockedOutAsync(employee))
        {
            return AuthErrors.LockedOut;
        }

        if (!await users.CheckPasswordAsync(employee, command.Password))
        {
            await users.AccessFailedAsync(employee); // locks after 5 failures
            return await users.IsLockedOutAsync(employee) ? AuthErrors.LockedOut : AuthErrors.InvalidCredentials;
        }

        if (employee.AccessFailedCount > 0)
        {
            await users.ResetAccessFailedCountAsync(employee);
        }

        return new SessionResult(await tokens.IssueAsync(employee, cancellationToken), employee.MustChangePassword);
    }
}
