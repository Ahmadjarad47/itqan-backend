using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>A raw material the component uses directly, per unit of the component (spec 05b).</summary>
public sealed record NodeMaterialResponse(Guid MaterialId, string Code, string Name, UnitOfMeasure Unit, decimal Quantity);
