using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetSimilarMaterials;

/// <summary>M2: cards whose name looks like <paramref name="Text"/> (score ≥ 0.5), best first, at most 10.</summary>
public sealed record GetSimilarMaterialsQuery(string Text) : IQuery<IReadOnlyList<SimilarMaterial>>;
