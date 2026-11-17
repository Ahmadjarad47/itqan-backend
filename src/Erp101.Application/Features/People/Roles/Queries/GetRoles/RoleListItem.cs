namespace Erp101.Application.Features.People.Roles.Queries.GetRoles;

public sealed record RoleListItem(
    Guid Id,
    string Name,
    string Description,
    string Color,
    bool IsSystem,
    bool IsAdministrator,
    int PermissionCount,
    int EmployeeCount);
