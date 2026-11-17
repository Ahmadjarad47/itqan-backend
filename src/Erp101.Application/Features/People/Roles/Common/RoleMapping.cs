using Erp101.Domain.People;

namespace Erp101.Application.Features.People.Roles.Common;

internal static class RoleMapping
{
    public static RoleResponse ToResponse(this Role role) => new(
        role.Id,
        role.Name,
        role.Description,
        role.Color,
        role.IsSystem,
        role.IsAdministrator,
        role.EffectivePermissions,
        role.Version);
}
