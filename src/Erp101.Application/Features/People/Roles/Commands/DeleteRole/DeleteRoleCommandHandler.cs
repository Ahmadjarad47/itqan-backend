using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Commands.DeleteRole;

internal sealed class DeleteRoleCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks, IUserContext user, IAccessService access) : ICommandHandler<DeleteRoleCommand>
{
    // One transaction: what is checked here stays true until the change is saved (see IDbLocks).
    public async ValueTask<Result> Handle(DeleteRoleCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result> RunAsync(DeleteRoleCommand command, CancellationToken cancellationToken)
    {
        await locks.LockRowAsync<Role>(command.Id, RowLock.Update, cancellationToken);

        var role = await db.Roles.SingleOrDefaultAsync(r => r.Id == command.Id, cancellationToken);
        if (role is null)
        {
            return RoleErrors.NotFound;
        }

        if (!role.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var allowed = await PrivilegeGuard.EnsureCoversAsync(user, access, role.EffectivePermissions, cancellationToken);
        if (allowed.IsFailure)
        {
            return allowed.Error; // R12
        }

        var deletable = role.EnsureDeletable(); // R2
        if (deletable.IsFailure)
        {
            return deletable;
        }

        var employees = await db.Employees.CountAsync(e => e.RoleId == command.Id, cancellationToken);
        if (employees > 0)
        {
            return RoleErrors.HasEmployees(employees); // R3
        }

        db.Roles.Remove(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
