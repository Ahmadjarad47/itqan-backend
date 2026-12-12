namespace Erp101.Api.Endpoints.Production.StationOperations.CreateStationOperation;

public sealed record CreateStationOperationRequest(Guid WorkstationId, string Name, decimal? SetupMinutes = null, decimal? RunMinutesPerUnit = null);
