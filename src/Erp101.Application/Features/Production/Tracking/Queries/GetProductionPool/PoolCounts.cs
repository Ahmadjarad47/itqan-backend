namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>How many make components are in each state (the pool's filter chips).</summary>
public sealed record PoolCounts(int All, int Unplanned, int Running, int Late, int Done);
