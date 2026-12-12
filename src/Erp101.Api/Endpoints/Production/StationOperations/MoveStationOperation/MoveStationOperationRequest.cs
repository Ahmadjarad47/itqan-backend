namespace Erp101.Api.Endpoints.Production.StationOperations.MoveStationOperation;

/// <summary>-1 one place up, +1 one place down.</summary>
public sealed record MoveStationOperationRequest(int Step);
