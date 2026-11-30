using Erp101.Domain.Production;

namespace Erp101.Domain.Bom;

/// <summary>
/// The cost of one unit of a component, built from the bottom of the tree: what it buys and the raw materials it uses,
/// its children times their quantities, and (when it is not bought) its routing. The tree's materials must be loaded.
/// </summary>
public static class CostRollup
{
    public static decimal UnitCost(
        BomTree tree,
        Guid nodeId,
        ILookup<Guid, RoutingOperation> routes,
        IReadOnlyDictionary<Guid, decimal> materialCosts,
        IReadOnlyDictionary<Guid, decimal> hourlyRates,
        decimal productionQuantity) =>
        Lines(tree, nodeId, routes, materialCosts, hourlyRates, productionQuantity)[nodeId].UnitCost;

    /// <summary>The cost line of the component and of everything below it.</summary>
    public static IReadOnlyDictionary<Guid, CostLine> Lines(
        BomTree tree,
        Guid nodeId,
        ILookup<Guid, RoutingOperation> routes,
        IReadOnlyDictionary<Guid, decimal> materialCosts,
        IReadOnlyDictionary<Guid, decimal> hourlyRates,
        decimal productionQuantity)
    {
        var lines = new Dictionary<Guid, CostLine>();
        var seen = new HashSet<Guid>(); // a parent loop cannot recurse forever
        Visit(tree.Node(nodeId) ?? throw new ArgumentException("Unknown component.", nameof(nodeId)), 0);
        return lines;

        decimal Visit(BomNode node, int depth)
        {
            seen.Add(node.Id);
            var children = depth >= BomTree.MaxDepth
                ? 0
                : tree.Children(node.Id).Where(c => !seen.Contains(c.Id)).Sum(c => Visit(c, depth + 1) * c.Quantity);

            var assigned = node.Materials.Sum(m => m.Quantity * materialCosts.GetValueOrDefault(m.MaterialId));
            var bought = node.Decision == SourcingDecision.Buy;
            var lot = productionQuantity * tree.QuantityPerEndProduct(node.Id);
            var operations = bought
                ? 0
                : routes[node.Id].Sum(o => OperationCosting.UnitCost(
                    o, o.WorkstationId is { } station ? hourlyRates.GetValueOrDefault(station) : 0, materialCosts, lot));

            var line = new CostLine(node.Id, assigned + (bought ? node.PurchaseUnitPrice ?? 0 : 0), children, operations);
            lines[node.Id] = line;
            return line.UnitCost;
        }
    }
}
