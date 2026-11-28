using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;

namespace Erp101.Application.Features.People.Roles.Queries.GetRolesFull;

/// <summary><c>GET roles?view=full</c>: the same order as the list, but each item is what <c>GET roles/{id}</c> returns (permissions and version).</summary>
public sealed record GetRolesFullQuery : IQuery<IReadOnlyList<RoleResponse>>;
