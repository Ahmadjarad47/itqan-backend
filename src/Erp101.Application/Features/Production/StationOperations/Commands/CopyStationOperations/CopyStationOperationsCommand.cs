using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Production.StationOperations.Common;

namespace Erp101.Application.Features.Production.StationOperations.Commands.CopyStationOperations;

/// <summary>
/// Spec 21, S12: copies operations of any station to <paramref name="WorkstationId"/>, so they need not be typed again. The originals stay;
/// the copies come at the end of the station's list, in their source order. Returns the copies.
/// </summary>
public sealed record CopyStationOperationsCommand(Guid WorkstationId, IReadOnlyList<Guid> OperationIds)
    : ICommand<IReadOnlyList<StationOperationResponse>>;
