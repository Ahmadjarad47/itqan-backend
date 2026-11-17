using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.People;

namespace Erp101.Application.Features.People.Auth.Queries.GetPermissions;

internal sealed class GetPermissionsQueryHandler : IQueryHandler<GetPermissionsQuery, IReadOnlyList<PermissionGroup>>
{
    public ValueTask<Result<IReadOnlyList<PermissionGroup>>> Handle(GetPermissionsQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Result.Success(Permissions.Groups));
}
