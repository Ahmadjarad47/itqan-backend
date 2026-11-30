using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

/// <summary>A raw material the tree uses, with the unit cost the calculation used (the what-if price when one was sent).</summary>
public sealed record CostingMaterial(Guid MaterialId, string Code, string Name, UnitOfMeasure Unit, decimal? UnitCost);
