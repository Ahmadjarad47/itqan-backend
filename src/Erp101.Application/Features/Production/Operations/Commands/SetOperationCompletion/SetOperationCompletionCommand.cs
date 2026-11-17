using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;

namespace Erp101.Application.Features.Production.Operations.Commands.SetOperationCompletion;

/// <summary>R7. Without <paramref name="ActualFinish"/> the existing finish date, or today, is used.</summary>
public sealed record SetOperationCompletionCommand(Guid Id, bool Completed, DateOnly? ActualFinish, uint ExpectedVersion)
    : ICommand<OperationResponse>;
