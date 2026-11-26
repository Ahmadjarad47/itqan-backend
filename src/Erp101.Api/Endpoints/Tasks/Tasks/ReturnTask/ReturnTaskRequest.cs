using Erp101.Domain.Tasks;

namespace Erp101.Api.Endpoints.Tasks.Tasks.ReturnTask;

public sealed record ReturnTaskRequest(TaskRejectReason Reason, string? Note);
