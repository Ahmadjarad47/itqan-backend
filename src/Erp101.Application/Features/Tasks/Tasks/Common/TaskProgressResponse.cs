namespace Erp101.Application.Features.Tasks.Tasks.Common;

public sealed record TaskProgressResponse(Guid Id, DateTimeOffset At, decimal CompletedQuantity, bool QualityOk, string Note);
