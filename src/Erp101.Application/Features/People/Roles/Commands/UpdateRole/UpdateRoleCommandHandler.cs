using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Roles.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Commands.UpdateRole;

internal sealed class UpdateRoleCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IUserContext user, IAccessService access)
    : ICommandHandler<UpdateRoleCommand, RoleResponse>
{
    public async ValueTask<Result<RoleResponse>> Handle(UpdateRoleCommand command, CancellationToken cancellationToken)
    {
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

        var name = command.Name.Trim();
        if (await db.Roles.AnyAsync(r => r.Name == name && r.Id != command.Id, cancellationToken))
        {
            return RoleErrors.NameTaken; // R7
        }

        role.Update(name, command.Description, command.Color);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return role.ToResponse();
    }
}
