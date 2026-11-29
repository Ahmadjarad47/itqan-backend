using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Common;

/// <summary>
/// R12: <c>admin.users</c> and <c>admin.roles</c> let someone manage people and roles, not climb above their own permissions.
/// The administrator holds every permission, so it always passes.
/// </summary>
internal static class PrivilegeGuard
{
    /// <summary>403 unless the caller holds every permission in <paramref name="wanted"/>.</summary>
    public static async Task<Result> EnsureCoversAsync(
        IUserContext user, IAccessService access, IEnumerable<string> wanted, CancellationToken cancellationToken)
    {
        var caller = user.UserId is { } id ? await access.GetAsync(id, cancellationToken) : null;
        return caller is not null && Permissions.Covers(caller.IsActive ? caller.Permissions : [], wanted)
            ? Result.Success()
            : PrivilegeErrors.BeyondOwnPermissions;
    }

    /// <summary>403 unless the caller holds everything the role grants. A missing role is left to the caller's own checks.</summary>
    public static async Task<Result> EnsureCoversRoleAsync(
        IApplicationDbContext db, IUserContext user, IAccessService access, Guid roleId, CancellationToken cancellationToken)
    {
        var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        return await EnsureCoversAsync(user, access, role?.EffectivePermissions ?? [], cancellationToken);
    }
}
