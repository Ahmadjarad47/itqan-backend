using Erp101.Domain.People;

namespace Erp101.Application.Features.People.Departments.Common;

internal static class DepartmentMapping
{
    public static DepartmentResponse ToResponse(this Department department) =>
        new(department.Id, department.Name, department.Icon, department.Version);
}
