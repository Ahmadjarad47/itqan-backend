using Erp101.Domain.Bom;

namespace Erp101.Domain.UnitTests.Bom;

public sealed class BomTreeTests
{
    private static BomNode Child(BomNode parent, string code, decimal quantity = 1) =>
        BomNode.CreateChild(parent, code, code, "", Discipline.Mechanical, null, quantity, UnitOfMeasure.Pcs);

    [Fact]
    public void Levels_and_quantity_per_end_product_follow_the_path()
    {
        var root = BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط", "", Discipline.Mechanical);
        var frame = Child(root, "ATL-1", 2);
        var bases = Child(frame, "ATL-1.1", 3);
        var profile = Child(bases, "ATL-1.1.1", 4);
        var tree = new BomTree([root, frame, bases, profile]);

        Assert.Equal(0, tree.Level(root.Id));
        Assert.Equal(3, tree.Level(profile.Id));
        Assert.Equal(24m, tree.QuantityPerEndProduct(profile.Id)); // 2 × 3 × 4, the root's own quantity is ignored
        Assert.Equal([root, frame, bases, profile], tree.Path(profile.Id));
        Assert.Equal(3, tree.Depth());
        Assert.Equal([frame, bases, profile], tree.Descendants(root.Id));
    }

    [Fact]
    public void Siblings_are_ordered_by_code_numerically()
    {
        var root = BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط", "", Discipline.Mechanical);
        var tenth = Child(root, "ATL-10");
        var second = Child(root, "ATL-2");
        var tree = new BomTree([root, tenth, second]);

        Assert.Equal([second, tenth], tree.Children(root.Id));
        Assert.Equal([(root, 0), (second, 1), (tenth, 1)], tree.Flatten());
    }

    [Fact]
    public void Suggested_codes_use_the_root_prefix_then_the_parent_code_B5()
    {
        var root = BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط", "", Discipline.Mechanical);
        var frame = Child(root, "ATL-1");

        Assert.Equal("ATL-2", BomTree.SuggestChildCode(root, new HashSet<string> { "ATL-200", "ATL-1" }));
        Assert.Equal("ATL-1.1", BomTree.SuggestChildCode(frame, new HashSet<string>()));
        Assert.Equal("PLC10-1", BomTree.SuggestChildCode(BomNode.CreateRoot(Guid.CreateVersion7(), "PLC10", "x", "", Discipline.Other), new HashSet<string>()));
    }

    [Fact]
    public void A_deleted_siblings_code_is_suggested_again_B5()
    {
        var root = BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط", "", Discipline.Mechanical);

        // ATL-2 was deleted: the first free number is suggested, not "children + 1" (which would collide with ATL-3).
        Assert.Equal("ATL-2", BomTree.SuggestChildCode(root, new HashSet<string> { "ATL-1", "ATL-3" }));
    }

    [Theory]
    [InlineData("ATL-2", "ATL-10", -1)]
    [InlineData("ATL-1.2", "ATL-1.10", -1)]
    [InlineData("ATL-1", "ATL-1.1", -1)]
    [InlineData("atl-1", "ATL-1", 0)]
    [InlineData("HP-1", "ATL-1", 1)]
    public void Codes_compare_like_people_read_them(string x, string y, int expected)
    {
        Assert.Equal(expected, Math.Sign(CodeComparer.Instance.Compare(x, y)));
    }
}
