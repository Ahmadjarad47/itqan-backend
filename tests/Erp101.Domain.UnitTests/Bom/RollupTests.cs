using Erp101.Domain.Bom;
using Erp101.Domain.Production;

namespace Erp101.Domain.UnitTests.Bom;

/// <summary>The same cases as the front end's <c>domain-rules.spec.ts</c>, so both sides give the same figures.</summary>
public sealed class RollupTests
{
    private static readonly Guid Steel = Guid.CreateVersion7();
    private static readonly Guid BoltCard = Guid.CreateVersion7();
    private static readonly Guid Station = Guid.CreateVersion7();
    private static readonly DateOnly Day = new(2026, 11, 1);

    private static BomNode Root() => BomNode.CreateRoot(Guid.CreateVersion7(), "R-1", "r", "", Discipline.Mechanical);

    private static BomNode Child(BomNode parent, string code, decimal quantity = 1) =>
        BomNode.CreateChild(parent, code, code, "", Discipline.Mechanical, null, quantity, UnitOfMeasure.Pcs);

    /// <summary>Setup 60′ and run 30′ on a station of 60 an hour, as the front end's test operation.</summary>
    private static RoutingOperation Operation(
        Guid node, OperationLocation location = OperationLocation.Internal, decimal hours = 8, decimal companyRate = 0, decimal external = 0) =>
        RoutingOperation.Create(node, new OperationPlan(
            10, "op", "", location, location == OperationLocation.Internal ? Station : null, null, companyRate, "", external, Day, Day, hours, 60, 30, "",
            OperationCostMode.Hourly, 0, location == OperationLocation.Internal ? 60 : 0, 0));

    private static readonly Dictionary<Guid, decimal> NoGroups = [];

    private static (BomTree Tree, BomNode Root, BomNode Frame, ILookup<Guid, RoutingOperation> Routes) Product()
    {
        var root = Root();
        var frame = Child(root, "R-1.1", 2);
        frame.SetMaterials([(Steel, 5)]);
        var bolt = Child(root, "R-1.2", 10);
        bolt.Decide(SourcingDecision.Buy);
        bolt.SetMaterials([(BoltCard, 1)]); // B8: a bought part costs its warehouse card
        return (new BomTree([root, frame, bolt]), root, frame, new[] { Operation(frame.Id) }.ToLookup(o => o.NodeId));
    }

    [Fact]
    public void Material_and_operation_costs_add_up_from_the_bottom()
    {
        var (tree, root, frame, routes) = Product();
        var materials = new Dictionary<Guid, decimal> { [Steel] = 2, [BoltCard] = 1.5m };

        // frame: 5 × 2 = 10 material; its operation over a lot of 2: setup 30 + run 30 = 60.
        Assert.Equal(70m, CostRollup.UnitCost(tree, frame.Id, routes, materials, NoGroups, 1));
        Assert.Equal((2 * 70m) + (10 * 1.5m), CostRollup.UnitCost(tree, root.Id, routes, materials, NoGroups, 1));
    }

    [Fact]
    public void A_raw_material_price_change_reaches_the_end_product()
    {
        var (tree, root, _, routes) = Product();

        var before = CostRollup.UnitCost(tree, root.Id, routes, new Dictionary<Guid, decimal> { [Steel] = 2, [BoltCard] = 1.5m }, NoGroups, 1);
        var after = CostRollup.UnitCost(tree, root.Id, routes, new Dictionary<Guid, decimal> { [Steel] = 3, [BoltCard] = 1.5m }, NoGroups, 1);

        Assert.Equal(10m, after - before);
    }

    [Fact]
    public void Labour_is_costed_by_where_the_operation_is_done()
    {
        var node = Guid.CreateVersion7();
        var none = new Dictionary<Guid, decimal>();

        Assert.Equal(60m, OperationCosting.UnitCost(Operation(node), none, 2));
        Assert.Equal(40m, OperationCosting.UnitCost(Operation(node, OperationLocation.Company, hours: 4, companyRate: 20), none, 2));
        Assert.Equal(12m, OperationCosting.UnitCost(Operation(node, OperationLocation.External, external: 12), none, 2));
    }

    [Fact]
    public void Progress_shows_on_the_component_and_then_on_its_parents()
    {
        var root = Root();
        var made = Child(root, "R-1.1");
        var bought = Child(root, "R-1.2");
        bought.Decide(SourcingDecision.Buy);
        var operation = Operation(made.Id);
        operation.UpdateProgress(ProgressMode.Percent, 80, 0, 0, true, "");
        var tree = new BomTree([root, made, bought]);

        var progress = ProgressRollup.Of(
            tree, root.Id, new[] { operation }.ToLookup(o => o.NodeId), new Dictionary<Guid, decimal> { [bought.Id] = 40 }, 1);

        Assert.Equal(60m, progress);
    }
}
