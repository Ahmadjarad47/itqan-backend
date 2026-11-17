namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

public sealed record ProductionPoolResponse(PoolCounts Counts, IReadOnlyList<PoolItem> Items);
