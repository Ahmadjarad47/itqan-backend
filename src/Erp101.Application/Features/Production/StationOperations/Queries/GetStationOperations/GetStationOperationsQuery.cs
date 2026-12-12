using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.StationOperations.Queries.GetStationOperations;

/// <summary>Spec 21: every station operation (a factory has tens), or one station's, by station code then order.</summary>
public sealed record GetStationOperationsQuery(Guid? WorkstationId) : IQuery<IReadOnlyList<StationOperationResponse>>;
