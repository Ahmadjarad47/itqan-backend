using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Access;

internal sealed class AccessService(IApplicationDbContext db, ICacheService cache, IAccessChangeNotifier notifier) : IAccessService
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    // The version in the key keeps entries written before a field was added from being read.
    private static string Key(Guid employeeId) => $"perm:v2:{employeeId}";

    /// <summary>Changes on every invalidation, so a read that overlapped one can tell its result may be stale.</summary>
    private static string GenerationKey(Guid employeeId) => $"permgen:{employeeId}";

    public async Task<UserAccess?> GetAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var cached = await cache.GetAsync<UserAccess>(Key(employeeId), cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var generation = await cache.GetAsync<string>(GenerationKey(employeeId), cancellationToken);
        var row = await db.Employees
            .AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Join(db.Roles, e => e.RoleId, r => r.Id, (e, r) => new { e.Id, e.IsActive, e.SecurityStamp, e.MustChangePassword, Role = r })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var access = new UserAccess(
            row.Id, row.IsActive, row.SecurityStamp ?? string.Empty, row.Role.Id, row.Role.IsAdministrator, row.Role.EffectivePermissions, row.MustChangePassword);

        // Cache first, then look again: either this sees an invalidation that happened meanwhile and takes the entry back,
        // or the invalidation's removal comes after this write.
        await cache.SetAsync(Key(employeeId), access, Lifetime, cancellationToken);
        if (await cache.GetAsync<string>(GenerationKey(employeeId), cancellationToken) != generation)
        {
            await cache.RemoveAsync(Key(employeeId), cancellationToken);
        }

        return access;
    }

    public async Task InvalidateAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        await cache.SetAsync(GenerationKey(employeeId), Guid.NewGuid().ToString("N"), Lifetime, cancellationToken);
        await cache.RemoveAsync(Key(employeeId), cancellationToken);
        await notifier.AccessChangedAsync(employeeId);
    }

    public async Task InvalidateRoleAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        var holders = await db.Employees.Where(e => e.RoleId == roleId).Select(e => e.Id).ToListAsync(cancellationToken);
        foreach (var id in holders)
        {
            await InvalidateAsync(id, cancellationToken);
        }
    }
}
