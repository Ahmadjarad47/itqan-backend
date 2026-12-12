namespace Erp101.Application.Features.Production.Operations.Commands.AddOperationsFromLine;

/// <summary>A station kept in the pick and the ids of its ticked operations (spec 21, S3, S4). None ticked = one operation named after the station.</summary>
public sealed record LineStationPick(Guid WorkstationId, IReadOnlyList<Guid>? OperationIds);
