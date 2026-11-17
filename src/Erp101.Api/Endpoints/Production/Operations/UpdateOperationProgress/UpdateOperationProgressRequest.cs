using Erp101.Domain.Production;

namespace Erp101.Api.Endpoints.Production.Operations.UpdateOperationProgress;

public sealed record UpdateOperationProgressRequest(
    ProgressMode ProgressMode,
    decimal ProgressPercent,
    decimal CompletedQuantity,
    decimal ActualHours,
    bool OnTime,
    string? DelayReason);
