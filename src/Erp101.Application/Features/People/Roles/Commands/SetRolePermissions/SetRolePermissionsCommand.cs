using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;

namespace Erp101.Application.Features.People.Roles.Commands.SetRolePermissions;

/// <summary>Replaces the role's permission set. Holders get the change on their next request (scenario 4).</summary>
public sealed record SetRolePermissionsCommand(Guid Id, IReadOnlyList<string> Permissions, uint ExpectedVersion)
    : ICommand<RoleResponse>;
