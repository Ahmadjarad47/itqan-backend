namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>Over every make component of the project filter.</summary>
public sealed record PoolTotals(int Components, int Operations, decimal PlannedHours, int ExternalOperations);
