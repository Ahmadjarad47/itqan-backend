using Erp101.Domain.Bom;

namespace Erp101.Domain.UnitTests.Bom;

/// <summary>Spec 10: a component carries at most one picture.</summary>
public sealed class BomNodeImageTests
{
    private static BomNode Node() => BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط تعبئة", "", Discipline.Mechanical);

    [Fact]
    public void A_new_component_has_no_picture()
    {
        Assert.Null(Node().ImageId);
    }

    [Fact]
    public void Setting_a_picture_replaces_the_previous_one_and_clearing_removes_it()
    {
        var node = Node();
        var first = Guid.CreateVersion7();
        var second = Guid.CreateVersion7();

        node.SetImage(first);
        Assert.Equal(first, node.ImageId);

        node.SetImage(second);
        Assert.Equal(second, node.ImageId);

        node.ClearImage();
        Assert.Null(node.ImageId);
    }

    [Fact]
    public void A_picture_does_not_change_the_component_data()
    {
        var node = Node();
        var (code, name, quantity) = (node.Code, node.Name, node.Quantity);

        node.SetImage(Guid.CreateVersion7());

        Assert.Equal((code, name, quantity), (node.Code, node.Name, node.Quantity));
    }
}
