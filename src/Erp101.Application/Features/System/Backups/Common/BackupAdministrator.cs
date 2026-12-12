using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Backups;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.System.Backups.Common;

/// <summary>
/// B1: the backup endpoints are for the administrator role only. It is not a catalog permission, so no other role can be given it:
/// the role's flag is what counts, even for a role that holds every permission.
/// </summary>
internal static class BackupAdministrator
{
    public static async Task<Result<BackupActor>> RequireAsync(IUserContext user, IAccessService access, IApplicationDbContext db, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } id || await access.GetAsync(id, cancellationToken) is not { IsActive: true, IsAdministrator: true })
        {
            return BackupErrors.AdministratorOnly;
        }

        var name = await db.Employees.AsNoTracking().Where(e => e.Id == id).Select(e => e.Name).SingleOrDefaultAsync(cancellationToken);
        return new BackupActor(id, name ?? string.Empty);
    }

    /// <summary>For the handlers that need no name.</summary>
    public static async Task<Error?> CheckAsync(IUserContext user, IAccessService access, CancellationToken cancellationToken) =>
        user.UserId is { } id && await access.GetAsync(id, cancellationToken) is { IsActive: true, IsAdministrator: true }
            ? null
            : BackupErrors.AdministratorOnly;
}
