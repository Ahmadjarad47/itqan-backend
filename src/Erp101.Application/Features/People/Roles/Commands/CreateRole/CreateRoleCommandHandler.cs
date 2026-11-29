using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Roles.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Commands.CreateRole;

internal sealed class CreateRoleCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IUserContext user, IAccessService access)
    : ICommandHandler<CreateRoleCommand, RoleResponse>
{
    public async ValueTask<Result<RoleResponse>> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name.Trim();
        if (await db.Roles.AnyAsync(r => r.Name == name, cancellationToken))
        {
            return RoleErrors.NameTaken; // R7
        }

        IReadOnlyList<string> permissions = [Permissions.DashboardView];
        if (command.CopyFromRoleId is { } sourceId)
        {
            var source = await db.Roles.AsNoTracking().SingleOrDefaultAsync(r => r.Id == sourceId, cancellationToken);
            if (source is null)
            {
                return RoleErrors.NotFound;
            }

            permissions = source.EffectivePermissions;
            var allowed = await PrivilegeGuard.EnsureCoversAsync(user, access, permissions, cancellationToken);
            if (allowed.IsFailure)
            {
                return allowed.Error; // R12
            }
        }

        var role = Role.Create(name, command.Description, command.Color, permissions);
        db.Roles.Add(role);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return role.ToResponse();
    }
}
