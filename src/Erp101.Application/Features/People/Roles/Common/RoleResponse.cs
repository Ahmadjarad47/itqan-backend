namespace Erp101.Application.Features.People.Roles.Common;

/// <summary>One role with its effective permissions. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record RoleResponse(
    Guid Id,
    string Name,
    string Description,
    string Color,
    bool IsSystem,
    bool IsAdministrator,
    IReadOnlyList<string> Permissions,
    uint Version);
