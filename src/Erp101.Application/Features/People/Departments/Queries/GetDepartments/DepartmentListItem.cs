namespace Erp101.Application.Features.People.Departments.Queries.GetDepartments;

public sealed record DepartmentListItem(Guid Id, string Name, string Icon, int EmployeeCount);
