using Erp101.Domain.Production;

namespace Erp101.Domain.Bom;

/// <summary>
/// Cumulative completion, 0–100. A bought component follows its purchase request. A made one averages its children and its
/// own route, whose operations weigh by their planned hours (at least one).
/// </summary>
public static class ProgressRollup
{
    public static decimal Of(
        BomTree tree,
        Guid nodeId,
        ILookup<Guid, RoutingOperation> routes,
        IReadOnlyDictionary<Guid, decimal> purchaseProgress,
        decimal productionQuantity)
    {
        var seen = new HashSet<Guid>();
        return tree.Node(nodeId) is { } start ? Visit(start, 0) : 0;

        decimal Visit(BomNode node, int depth)
        {
            seen.Add(node.Id);
            if (node.Decision == SourcingDecision.Buy)
            {
                return purchaseProgress.GetValueOrDefault(node.Id);
            }

            var parts = new List<decimal>();
            if (depth < BomTree.MaxDepth)
            {
                parts.AddRange(tree.Children(node.Id).Where(c => !seen.Contains(c.Id)).Select(c => Visit(c, depth + 1)));
            }

            var route = routes[node.Id].ToList();
            if (route.Count > 0)
            {
                var lot = productionQuantity * tree.QuantityPerEndProduct(node.Id);
                parts.Add(route.Sum(o => OperationCosting.Progress(o, lot) * Math.Max(o.PlannedHours, 1))
                    / route.Sum(o => Math.Max(o.PlannedHours, 1)));
            }

            return parts.Count == 0 ? 0 : parts.Average();
        }
    }
}
