using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Auth.Commands.RemoveBlockRateLimit;

internal sealed class RemoveBlockRateLimitCommandHandler(
    IApplicationDbContext db,
    IUserContext user,
    IAccessService access,
    ILoginThrottle throttle) : ICommandHandler<RemoveBlockRateLimitCommand>
{
    public async ValueTask<Result> Handle(RemoveBlockRateLimitCommand command, CancellationToken cancellationToken)
    {
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(e => e.Id == command.Id, cancellationToken);
        if (employee is null)
        {
            return EmployeeErrors.NotFound;
        }

        var allowed = await PrivilegeGuard.EnsureCoversRoleAsync(db, user, access, employee.RoleId, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error; // R12
        }

        await throttle.ClearAsync(employee.NormalizedEmail!, CancellationToken.None); // sign-in works at once
        return Result.Success();
    }
}
