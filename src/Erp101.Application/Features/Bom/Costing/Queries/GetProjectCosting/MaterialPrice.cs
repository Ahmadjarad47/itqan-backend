namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>A material's what-if unit cost.</summary>
public sealed record MaterialPrice(Guid MaterialId, decimal UnitCost);
