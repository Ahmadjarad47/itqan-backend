using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;

namespace Erp101.Application.Features.Production.Operations.Commands.RejectOperationQuality;

/// <summary>
/// R9: the work goes back to <paramref name="ReworkSequence"/>. The other operations from there on are reopened without
/// their own If-Match: that is part of the rejection itself.
/// </summary>
public sealed record RejectOperationQualityCommand(Guid Id, int ReworkSequence, string Note, uint ExpectedVersion)
    : ICommand<OperationResponse>;
