using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Roles.Queries.GetRoles;

/// <summary>Built-in roles first, then by name (as the front end's RoleStore.sorted).</summary>
public sealed record GetRolesQuery : IQuery<IReadOnlyList<RoleListItem>>;
