namespace Erp101.Application.Features.People.Employees.Queries.GetEmployees;

public sealed record EmployeeListItem(
    Guid Id,
    string Name,
    string Title,
    string Email,
    Guid DepartmentId,
    string DepartmentName,
    Guid RoleId,
    string RoleName,
    bool IsActive);
