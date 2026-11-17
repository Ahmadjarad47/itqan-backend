namespace Erp101.Domain.People;

public sealed record PermissionGroup(string Module, string Icon, IReadOnlyList<PermissionInfo> Permissions);
