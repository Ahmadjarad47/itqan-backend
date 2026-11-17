namespace Erp101.Api.Endpoints.People.Employees.UpdateEmployee;

public sealed record UpdateEmployeeRequest(string Name, string Title, string Email, Guid DepartmentId, Guid RoleId);
