using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;

namespace Erp101.Application.Features.Production.Operations.Commands.PassOperationQuality;

/// <summary>R8.</summary>
public sealed record PassOperationQualityCommand(Guid Id, uint ExpectedVersion) : ICommand<OperationResponse>;
