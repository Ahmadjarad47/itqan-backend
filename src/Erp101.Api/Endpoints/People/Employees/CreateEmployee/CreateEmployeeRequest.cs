namespace Erp101.Api.Endpoints.People.Employees.CreateEmployee;

public sealed record CreateEmployeeRequest(string Name, string Title, string Email, Guid DepartmentId, Guid RoleId, string Password);
