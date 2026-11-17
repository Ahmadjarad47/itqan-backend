using Erp101.Domain.Bom;

namespace Erp101.Domain.UnitTests.Bom;

public sealed class BomNodeTests
{
    private static BomNode Root() => BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط تعبئة", "", Discipline.Mechanical);

    [Fact]
    public void The_root_is_one_piece_decided_as_make_B1()
    {
        var root = Root();

        Assert.True(root.IsRoot);
        Assert.Equal(1m, root.Quantity);
        Assert.Equal(UnitOfMeasure.Pcs, root.Unit);
        Assert.Equal(SourcingDecision.Make, root.Decision);
    }

    [Fact]
    public void A_child_takes_its_parents_project_and_starts_undecided_B9()
    {
        var root = Root();

        var child = BomNode.CreateChild(root, "ATL-1", "الهيكل", "", Discipline.Mechanical, null, 2.5m, UnitOfMeasure.M);

        Assert.Equal(root.ProjectId, child.ProjectId);
        Assert.Equal(root.Id, child.ParentId);
        Assert.Null(child.Decision);
        Assert.False(child.IsRoot);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantity_must_be_positive_B6(decimal quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BomNode.CreateChild(Root(), "ATL-1", "x", "", Discipline.Other, null, quantity, UnitOfMeasure.Pcs));
    }

    [Fact]
    public void The_root_cannot_be_deleted_alone_B2()
    {
        var root = Root();
        var child = BomNode.CreateChild(root, "ATL-1", "x", "", Discipline.Other, null, 1, UnitOfMeasure.Pcs);

        Assert.Equal(BomNodeErrors.RootNotDeletable, root.EnsureDeletable().Error);
        Assert.True(child.EnsureDeletable().IsSuccess);
    }

    [Fact]
    public void Changing_the_decision_raises_an_event_for_procurement()
    {
        var child = BomNode.CreateChild(Root(), "ATL-1", "x", "", Discipline.Other, null, 1, UnitOfMeasure.Pcs);

        child.Decide(SourcingDecision.Buy, 14m);
        child.Decide(SourcingDecision.Buy, 15m); // same decision, new price: no event

        var decided = Assert.IsType<SourcingDecided>(Assert.Single(child.DomainEvents));
        Assert.Null(decided.Previous);
        Assert.Equal(SourcingDecision.Buy, decided.Current);
        Assert.Equal(15m, child.PurchaseUnitPrice);
    }

    [Fact]
    public void Purchase_price_cannot_be_negative_B8()
    {
        var child = BomNode.CreateChild(Root(), "ATL-1", "x", "", Discipline.Other, null, 1, UnitOfMeasure.Pcs);

        Assert.Throws<ArgumentOutOfRangeException>(() => child.Decide(SourcingDecision.Buy, -1m));
    }
}
