using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Queries.GetRoles;

internal sealed class GetRolesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetRolesQuery, IReadOnlyList<RoleListItem>>
{
    public async ValueTask<Result<IReadOnlyList<RoleListItem>>> Handle(GetRolesQuery query, CancellationToken cancellationToken)
    {
        var rows = await db.Roles
            .AsNoTracking()
            .OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name)
            .Select(r => new { Role = r, Employees = db.Employees.Count(e => e.RoleId == r.Id) })
            .ToListAsync(cancellationToken);

        return rows.ConvertAll(x => new RoleListItem(
            x.Role.Id,
            x.Role.Name,
            x.Role.Description,
            x.Role.Color,
            x.Role.IsSystem,
            x.Role.IsAdministrator,
            x.Role.EffectivePermissions.Count,
            x.Employees));
    }
}
