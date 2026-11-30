using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>
/// One component. <c>Quantity</c> is per parent (1 for the end product), <c>LotSize</c> what the whole order needs,
/// <c>ExtendedCost</c> the unit cost times the quantity, and <c>Share</c> (0–1) its part of the end product's cost.
/// </summary>
public sealed record NodeCosting(
    Guid NodeId,
    Guid? ParentId,
    string Code,
    string Name,
    int Level,
    decimal Quantity,
    decimal LotSize,
    SourcingDecision? Decision,
    decimal? PurchaseUnitPrice,
    decimal Progress,
    decimal? OwnMaterial,
    decimal? ChildrenCost,
    decimal? OperationCost,
    decimal? UnitCost,
    decimal? ExtendedCost,
    decimal? Share,
    IReadOnlyList<RouteStepCosting> Operations);
