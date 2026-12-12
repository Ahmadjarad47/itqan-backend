namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>
/// The whole tree, depth first. Every money value is null for a caller without costing.view. <c>MaterialCost</c> and
/// <c>ProcessCost</c> split the cost of one end product across all levels. <c>MissingPrices</c> are the bought components with
/// no warehouse material assigned, or with one the warehouse has no price for (B8): the cost is incomplete while the list is not empty.
/// </summary>
public sealed record ProjectCostingResponse(
    Guid ProjectId,
    int ProductionQuantity,
    decimal? UnitCost,
    decimal? OrderCost,
    decimal? MaterialCost,
    decimal? ProcessCost,
    IReadOnlyList<NodeCosting> Nodes,
    IReadOnlyList<CostingMaterial> Materials,
    IReadOnlyList<Guid> MissingPrices);
