using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.People.Roles.Common;

namespace Erp101.Application.Features.People.Roles.Commands.CreateRole;

/// <summary>R11: permissions are copied from <paramref name="CopyFromRoleId"/>, otherwise only dashboard.view.</summary>
public sealed record CreateRoleCommand(string Name, string Description, string Color, Guid? CopyFromRoleId)
    : ICommand<RoleResponse>;
