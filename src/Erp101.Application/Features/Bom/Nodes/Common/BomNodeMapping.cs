using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Common;

internal static class BomNodeMapping
{
    /// <summary><paramref name="tree"/> is the node's whole project tree (level, path and children come from it).</summary>
    public static BomNodeResponse ToResponse(this BomNode node, BomTree tree, IReadOnlyList<NodeMaterialResponse> materials, string? ownerName, NodeVersionInfo versions)
    {
        var level = tree.Level(node.Id);
        return new BomNodeResponse(
            node.Id,
            node.ProjectId,
            node.ParentId,
            node.Code,
            node.Name,
            node.Description,
            node.Discipline,
            node.OwnerId,
            node.Quantity,
            node.Unit,
            node.Decision,
            node.PurchaseUnitPrice,
            node.ImageId,
            level,
            BomLevels.Title(level),
            tree.QuantityPerEndProduct(node.Id),
            [.. tree.Path(node.Id).Select(n => new BomNodeLink(n.Id, n.Code, n.Name))],
            [.. tree.Children(node.Id).Select(c => new BomNodeChild(
                c.Id, c.Code, c.Name, c.Discipline, c.OwnerId, c.Quantity, c.Unit, c.Decision, c.ImageId, tree.Children(c.Id).Count))],
            materials,
            node.CreatedAt,
            node.Version,
            CustomFields: node.CustomFields,
            OwnerName: ownerName,
            Variability: node.Variability,
            Criteria: node.Criteria,
            VariabilityNote: node.VariabilityNote,
            InfluenceRole: node.InfluenceRole,
            CurrentVersionId: node.CurrentVersionId,
            CurrentVersionCode: versions.CurrentVersionCode,
            ActiveVersionCount: versions.ActiveVersionCount);
    }
}
