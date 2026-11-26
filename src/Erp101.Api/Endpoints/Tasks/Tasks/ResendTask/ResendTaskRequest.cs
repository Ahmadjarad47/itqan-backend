namespace Erp101.Api.Endpoints.Tasks.Tasks.ResendTask;

public sealed record ResendTaskRequest(Guid DepartmentId, Guid AssigneeId, string? Note);
