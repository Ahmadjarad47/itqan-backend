namespace Erp101.Application.Features.People.Employees.Common;

/// <summary>One employee. <see cref="Version"/> is sent as the ETag.</summary>
public sealed record EmployeeResponse(
    Guid Id,
    string Name,
    string Title,
    string Email,
    Guid DepartmentId,
    Guid RoleId,
    bool IsActive,
    bool? MustChangePassword,
    uint Version);
