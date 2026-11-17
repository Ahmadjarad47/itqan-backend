using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>One input as sent and returned: a component or another operation, and how many.</summary>
public sealed record OperationInputData(OperationInputKind Kind, Guid RefId, decimal Quantity);
