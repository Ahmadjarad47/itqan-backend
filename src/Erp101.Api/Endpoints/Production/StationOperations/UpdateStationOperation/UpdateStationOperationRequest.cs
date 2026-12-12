namespace Erp101.Api.Endpoints.Production.StationOperations.UpdateStationOperation;

public sealed record UpdateStationOperationRequest(Guid WorkstationId, string Name, decimal? SetupMinutes = null, decimal? RunMinutesPerUnit = null);
