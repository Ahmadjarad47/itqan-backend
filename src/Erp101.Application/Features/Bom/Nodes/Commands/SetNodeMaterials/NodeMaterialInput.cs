namespace Erp101.Application.Features.Bom.Nodes.Commands.SetNodeMaterials;

/// <summary>A card and how much of it one unit of the component uses.</summary>
public sealed record NodeMaterialInput(Guid MaterialId, decimal Quantity);
