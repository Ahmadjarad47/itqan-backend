using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;

namespace Erp101.Application.Features.People.Roles.Commands.UpdateRole;

/// <summary>Name, description and color only. <paramref name="ExpectedVersion"/> comes from If-Match.</summary>
public sealed record UpdateRoleCommand(Guid Id, string Name, string Description, string Color, uint ExpectedVersion)
    : ICommand<RoleResponse>;
