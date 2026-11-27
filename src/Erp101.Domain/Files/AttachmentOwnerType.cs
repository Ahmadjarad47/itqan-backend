namespace Erp101.Domain.Files;

/// <summary>What a file is attached to. Sent as kebab-case text: bom-node, material, purchase, stock-movement, task.</summary>
public enum AttachmentOwnerType
{
    BomNode = 0,
    Material = 1,
    Purchase = 2,
    StockMovement = 3,
    Task = 4,
}
