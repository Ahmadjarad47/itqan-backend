namespace Erp101.Application.Features.Inventory.Materials.Queries.GetSimilarMaterials;

/// <summary><see cref="Score"/> in [0, 1]: 1 when the name contains the text.</summary>
public sealed record SimilarMaterial(Guid Id, string Code, string Name, decimal Score);
