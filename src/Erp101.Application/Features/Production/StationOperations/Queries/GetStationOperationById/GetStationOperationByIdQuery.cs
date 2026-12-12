using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.StationOperations.Queries.GetStationOperationById;

public sealed record GetStationOperationByIdQuery(Guid Id) : IQuery<StationOperationResponse>;
