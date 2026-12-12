namespace Erp101.Api.Endpoints.Production.StationOperations.CopyStationOperations;

public sealed record CopyStationOperationsRequest(Guid WorkstationId, IReadOnlyList<Guid> OperationIds);
