namespace Erp101.Api.Endpoints.People.Roles.SetRolePermissions;

public sealed record SetRolePermissionsRequest(IReadOnlyList<string> Permissions);
