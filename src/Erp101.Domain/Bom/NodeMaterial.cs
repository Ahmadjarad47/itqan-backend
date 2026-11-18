using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>
/// A raw material card a component uses directly, per unit of the component (the front end's <c>materials[]</c>).
/// Part of its node: changed only through <see cref="BomNode.SetMaterials"/>.
/// </summary>
public sealed class NodeMaterial : Entity
{
    private NodeMaterial() { }

    internal NodeMaterial(Guid nodeId, Guid materialId, decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Material quantity must be greater than zero (P6).");
        }

        NodeId = nodeId;
        MaterialId = materialId;
        Quantity = quantity;
    }

    public Guid NodeId { get; private set; }

    public Guid MaterialId { get; private set; }

    public decimal Quantity { get; private set; }
}
