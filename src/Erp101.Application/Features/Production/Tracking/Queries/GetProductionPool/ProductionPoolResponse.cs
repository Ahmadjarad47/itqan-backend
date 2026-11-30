namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary><c>Total</c> is how many components match the project and state filters, on every page together.</summary>
public sealed record ProductionPoolResponse(
    PoolCounts Counts, IReadOnlyList<PoolItem> Items, int Page, int PageSize, int Total, PoolTotals Totals);
