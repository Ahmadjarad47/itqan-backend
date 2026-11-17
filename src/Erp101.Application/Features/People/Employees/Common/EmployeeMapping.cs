using Erp101.Domain.People;

namespace Erp101.Application.Features.People.Employees.Common;

internal static class EmployeeMapping
{
    public static EmployeeResponse ToResponse(this Employee employee) => new(
        employee.Id,
        employee.Name,
        employee.Title,
        employee.Email!,
        employee.DepartmentId,
        employee.RoleId,
        employee.IsActive,
        employee.MustChangePassword,
        employee.Version);
}
