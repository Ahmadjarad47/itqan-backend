using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Organization;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>
/// Spec 13, C13: the product tree with the chosen versions, copied so later edits of the tree never change a model. Two configurations with
/// the same choices and the same tree content have the same <see cref="KeyOf"/>, so they are the same model.
/// </summary>
internal static class ConfigurationFreezer
{
    public static IReadOnlyList<FrozenNode> Describe(ProjectVersioning versioning, IReadOnlyDictionary<Guid, Guid> selections)
    {
        var tree = new BomTree(versioning.Nodes.Values);
        return [.. tree.Flatten().Select(row =>
        {
            var node = row.Node;
            var version = selections.TryGetValue(node.Id, out var versionId) ? versioning.Version(versionId) : null;
            return new FrozenNode(
                node.Id,
                node.ParentId,
                node.ParentId is { } parent ? versioning.Nodes[parent].Code : string.Empty,
                node.Code,
                node.Name,
                node.Quantity,
                node.Unit,
                version?.Id,
                version?.Number);
        })];
    }

    /// <summary>A hash of the tree's content and the chosen versions: codes, quantities, units and version numbers, not ids.</summary>
    public static string KeyOf(IReadOnlyList<FrozenNode> nodes)
    {
        var lines = nodes
            .Select(n => string.Create(CultureInfo.InvariantCulture, $"{n.ParentCode}|{n.Code}|{n.Quantity:0.####}|{n.Unit}|{n.VersionNumber}"))
            .Order(StringComparer.Ordinal);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
    }

    public static IEnumerable<ModelConfigurationItem> ItemsOf(Guid modelId, IReadOnlyList<FrozenNode> nodes) =>
        nodes.Select(n => new ModelConfigurationItem(
            modelId, n.NodeId, n.ParentNodeId, n.Code, n.Name, n.Quantity, n.Unit, n.VersionId, n.VersionNumber));
}
