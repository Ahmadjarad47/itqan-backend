using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.People.Roles.Commands.DeleteRole;

/// <summary>R2 (not built-in) and R3 (no employees).</summary>
public sealed record DeleteRoleCommand(Guid Id, uint ExpectedVersion) : ICommand;
