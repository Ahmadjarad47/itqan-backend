namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>One routing operation: its own completion and what one unit costs there.</summary>
public sealed record RouteStepCosting(
    Guid OperationId, decimal Progress, decimal? Labour, decimal? Consumables, decimal? Subcontract, decimal? UnitCost, Guid? GroupId = null);
