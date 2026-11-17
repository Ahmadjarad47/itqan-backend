using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.People;

namespace Erp101.Application.Features.People.Auth.Queries.GetPermissions;

/// <summary>The 20 permissions grouped by module, with their Arabic labels (for the roles screen).</summary>
public sealed record GetPermissionsQuery : IQuery<IReadOnlyList<PermissionGroup>>;
