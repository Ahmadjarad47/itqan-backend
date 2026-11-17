using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Roles.Queries.GetRoleById;

internal sealed class GetRoleByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetRoleByIdQuery, RoleResponse>
{
    public async ValueTask<Result<RoleResponse>> Handle(GetRoleByIdQuery query, CancellationToken cancellationToken)
    {
        var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(r => r.Id == query.Id, cancellationToken);
        return role is null ? RoleErrors.NotFound : role.ToResponse();
    }
}
