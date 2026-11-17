using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Commands.SetRolePermissions;

internal sealed class SetRolePermissionsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IAccessService access)
    : ICommandHandler<SetRolePermissionsCommand, RoleResponse>
{
    public async ValueTask<Result<RoleResponse>> Handle(SetRolePermissionsCommand command, CancellationToken cancellationToken)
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

        var result = role.SetPermissions(command.Permissions); // R1, unknown keys
        if (result.IsFailure)
        {
            return result.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await access.InvalidateRoleAsync(role.Id, cancellationToken);
        return role.ToResponse();
    }
}
