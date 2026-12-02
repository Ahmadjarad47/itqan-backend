namespace Erp101.Api.Endpoints.Production.Workstations.AddWorkstationRate;

public sealed record AddWorkstationRateRequest(decimal Rate, DateOnly EffectiveFrom);
