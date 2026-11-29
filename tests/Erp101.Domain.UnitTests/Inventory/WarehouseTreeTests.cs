using Erp101.Domain.Inventory;

namespace Erp101.Domain.UnitTests.Inventory;

public sealed class WarehouseTreeTests
{
    private static readonly Guid Root = Guid.NewGuid();
    private static readonly Guid Child = Guid.NewGuid();
    private static readonly Guid Leaf = Guid.NewGuid();
    private static readonly Guid Sibling = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    // listed children first: the order of the input must not matter
    private static readonly WarehouseTree Tree = new([(Leaf, Child), (Sibling, Root), (Child, Root), (Root, null), (Other, null)]);

    [Fact]
    public void Subtree_is_the_warehouse_and_everything_below_it()
    {
        Assert.Equal(new HashSet<Guid> { Root, Child, Leaf, Sibling }, Tree.Subtree(Root));
        Assert.Equal(new HashSet<Guid> { Child, Leaf }, Tree.Subtree(Child));
        Assert.Equal(new HashSet<Guid> { Leaf }, Tree.Subtree(Leaf));
    }

    [Fact]
    public void Ancestors_start_with_the_warehouse_and_go_up()
    {
        Assert.Equal([Leaf, Child, Root], Tree.SelfAndAncestors(Leaf));
        Assert.Equal([Root], Tree.SelfAndAncestors(Root));
        Assert.Empty(Tree.SelfAndAncestors(Guid.NewGuid()));
    }

    [Fact]
    public void A_cycle_in_the_data_ends_instead_of_looping()
    {
        var tree = new WarehouseTree([(Root, Child), (Child, Root)]);

        Assert.Equal(new HashSet<Guid> { Root, Child }, tree.Subtree(Root));
        Assert.Equal([Root, Child], tree.SelfAndAncestors(Root));
    }
}
