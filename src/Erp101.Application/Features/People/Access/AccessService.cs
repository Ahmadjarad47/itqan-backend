using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Access;

internal sealed class AccessService(IApplicationDbContext db, ICacheService cache) : IAccessService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private static string Key(Guid employeeId) => $"perm:{employeeId}";

    public async Task<UserAccess?> GetAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var cached = await cache.GetAsync<UserAccess>(Key(employeeId), cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var row = await db.Employees
            .AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Join(db.Roles, e => e.RoleId, r => r.Id, (e, r) => new { e.Id, e.IsActive, e.SecurityStamp, Role = r })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var access = new UserAccess(
            row.Id, row.IsActive, row.SecurityStamp ?? string.Empty, row.Role.Id, row.Role.IsAdministrator, row.Role.EffectivePermissions);

        await cache.SetAsync(Key(employeeId), access, Lifetime, cancellationToken);
        return access;
    }

    public Task InvalidateAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(Key(employeeId), cancellationToken);

    public async Task InvalidateRoleAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var holders = await db.Employees.Where(e => e.RoleId == roleId).Select(e => e.Id).ToListAsync(cancellationToken);
        foreach (var id in holders)
        {
            await InvalidateAsync(id, cancellationToken);
        }
    }
}
