using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperationProgress;

/// <summary>What the shop floor reports: progress (percent or quantity), actual hours, on time or why late.</summary>
public sealed record UpdateOperationProgressCommand(
    Guid Id,
    ProgressMode ProgressMode,
    decimal ProgressPercent,
    decimal CompletedQuantity,
    decimal ActualHours,
    bool OnTime,
    string DelayReason,
    uint ExpectedVersion) : ICommand<OperationResponse>;
