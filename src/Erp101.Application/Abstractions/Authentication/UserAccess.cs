namespace Erp101.Application.Abstractions.Authentication;

public sealed record UserAccess(
    Guid EmployeeId,
    bool IsActive,
    string SecurityStamp,
    Guid RoleId,
    bool IsAdministrator,
    IReadOnlyList<string> Permissions,
    bool MustChangePassword = false)
{
    public bool Has(string permission) => IsActive && Permissions.Contains(permission);
}
