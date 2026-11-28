using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Queries.GetRolesFull;

internal sealed class GetRolesFullQueryHandler(IApplicationDbContext db) : IQueryHandler<GetRolesFullQuery, IReadOnlyList<RoleResponse>>
{
    public async ValueTask<Result<IReadOnlyList<RoleResponse>>> Handle(GetRolesFullQuery query, CancellationToken cancellationToken)
    {
        var roles = await db.Roles.AsNoTracking().OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name).ToListAsync(cancellationToken);
        return roles.ConvertAll(r => r.ToResponse());
    }
}
