using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.Operations.Common;

namespace Erp101.Application.Features.Production.Operations.Queries.GetOperationById;

public sealed record GetOperationByIdQuery(Guid Id) : IQuery<OperationResponse>;
