using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Auth.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Commands.Login;

internal sealed class LoginCommandHandler(UserManager<Employee> users, IApplicationDbContext db, ITokenService tokens, ILoginThrottle throttle)
    : ICommandHandler<LoginCommand, SessionResult>
{
    public async ValueTask<Result<SessionResult>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var normalized = users.NormalizeEmail(command.Email.Trim());
        var allowed = await throttle.TryBeginAttemptAsync(normalized, command.Client, cancellationToken);
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(e => e.NormalizedEmail == normalized, cancellationToken);

        // R10 and "reveal nothing": blocked, unknown, inactive and wrong password all answer the same, after the same hashing
        // work. A failure writes nothing to the employee, so it changes no version, audit row or live signal.
        var usable = allowed && employee is { IsActive: true, PasswordHash: not null };
        var verified = users.PasswordHasher.VerifyHashedPassword(
            null!, usable ? employee!.PasswordHash! : DummyHash.For(users), command.Password); // the hasher ignores the user
        if (!usable || verified == PasswordVerificationResult.Failed)
        {
            return AuthErrors.InvalidCredentials;
        }

        await throttle.SucceededAsync(normalized, command.Client, cancellationToken);
        return new SessionResult(await tokens.IssueAsync(employee!, cancellationToken), employee!.MustChangePassword);
    }
}
