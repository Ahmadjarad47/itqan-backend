namespace Erp101.Api.Endpoints.Tasks.Tasks.LogTaskProgress;

public sealed record LogTaskProgressRequest(decimal CompletedQuantity, bool QualityOk, string? Note);
