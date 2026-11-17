namespace Erp101.Api.Endpoints.People.Roles.CreateRole;

public sealed record CreateRoleRequest(string Name, string Description, string Color, Guid? CopyFromRoleId);
