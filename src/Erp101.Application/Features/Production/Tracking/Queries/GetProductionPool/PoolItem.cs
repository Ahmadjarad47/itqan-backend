using Erp101.Domain.Bom;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Tracking.Queries.GetProductionPool;

/// <summary>
/// One make component: its route's size, window, progress and state, its lot size (R11) and what its own operations cost per
/// unit (null without costing.view).
/// </summary>
public sealed record PoolItem(
    Guid NodeId,
    string Code,
    string Name,
    Guid ProjectId,
    string ProjectCode,
    int Level,
    int OperationCount,
    decimal PlannedHours,
    int ExternalOperations,
    DateOnly? Start,
    DateOnly? End,
    decimal Progress,
    PoolState State,
    decimal LotSize,
    Discipline Discipline,
    decimal? OperationCost);
