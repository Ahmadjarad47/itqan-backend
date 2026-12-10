using Erp101.Domain.Bom;
using Erp101.Domain.Organization;

namespace Erp101.Domain.UnitTests.Bom;

/// <summary>Spec 19, K1: a variable component has one current version, one of its own active versions.</summary>
public sealed class CurrentVersionTests
{
    private static BomNode Variable()
    {
        var node = BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-200", "خط تعبئة", "", Discipline.Mechanical);
        node.Classify(NodeVariability.Variable, [], "", InfluenceRole.Influencer);
        return node;
    }

    private static NodeVersion Version(BomNode node, int number) => NodeVersion.Create(node.Id, number, "", null);

    [Fact]
    public void Becoming_variable_makes_the_first_version_current()
    {
        var node = Variable();
        var v1 = Version(node, 1);

        node.EnsureCurrentVersion([v1]);

        Assert.Equal(v1.Id, node.CurrentVersionId);
    }

    [Fact]
    public void A_valid_current_version_is_kept_when_other_versions_come_and_go()
    {
        var node = Variable();
        var (v1, v2) = (Version(node, 1), Version(node, 2));
        node.EnsureCurrentVersion([v1]);

        node.EnsureCurrentVersion([v1, v2]);

        Assert.Equal(v1.Id, node.CurrentVersionId);
    }

    [Fact]
    public void Retiring_the_current_version_makes_the_highest_remaining_active_one_current()
    {
        var node = Variable();
        var (v1, v2, v3) = (Version(node, 1), Version(node, 2), Version(node, 3));
        node.EnsureCurrentVersion([v1]);
        node.EnsureCurrentVersion([v1, v2, v3]);
        Assert.Equal(v1.Id, node.CurrentVersionId);

        v1.Retire();
        node.EnsureCurrentVersion([v1, v2, v3]);

        Assert.Equal(v3.Id, node.CurrentVersionId);
    }

    [Fact]
    public void Deleting_the_current_version_moves_it_too()
    {
        var node = Variable();
        var (v1, v2) = (Version(node, 1), Version(node, 2));
        node.EnsureCurrentVersion([v1, v2]);

        node.EnsureCurrentVersion([v2]);

        Assert.Equal(v2.Id, node.CurrentVersionId);
    }

    [Fact]
    public void Going_back_to_fixed_clears_the_current_version()
    {
        var node = Variable();
        node.EnsureCurrentVersion([Version(node, 1)]);

        node.Classify(NodeVariability.Fixed, [], "", null);
        node.EnsureCurrentVersion([]);

        Assert.Null(node.CurrentVersionId);
    }

    [Fact]
    public void Only_an_active_version_of_the_same_variable_component_can_be_set()
    {
        var node = Variable();
        var other = Variable();
        var v1 = Version(node, 1);
        var retired = Version(node, 2);
        retired.Retire();

        Assert.True(node.SetCurrentVersion(v1).IsSuccess);
        Assert.Equal(v1.Id, node.CurrentVersionId);
        Assert.Equal("NodeVersion.NotCurrentCandidate", node.SetCurrentVersion(retired).Error.Code);
        Assert.Equal("NodeVersion.NotCurrentCandidate", node.SetCurrentVersion(Version(other, 1)).Error.Code);

        var fixedNode = BomNode.CreateRoot(Guid.CreateVersion7(), "ATL-300", "ثابت", "", Discipline.Mechanical);
        Assert.Equal("BomNode.NotVariable", fixedNode.SetCurrentVersion(Version(fixedNode, 1)).Error.Code);
    }

    [Fact]
    public void A_copy_of_a_component_keeps_its_data_and_classification_but_not_its_ids()
    {
        var source = Variable();
        source.Update("ATL-200", "خط تعبئة", "وصف", Discipline.Electrical, null, 2, UnitOfMeasure.Pcs);
        source.Decide(SourcingDecision.Buy, 12.5m);
        var projectId = Guid.CreateVersion7();

        var copy = BomNode.CopyOf(source, projectId, parentId: null, "PRD1-200", "اسم جديد");

        Assert.NotEqual(source.Id, copy.Id);
        Assert.Equal(projectId, copy.ProjectId);
        Assert.Equal("PRD1-200", copy.Code);
        Assert.Equal("اسم جديد", copy.Name);
        Assert.Equal(source.Quantity, copy.Quantity);
        Assert.Equal(SourcingDecision.Buy, copy.Decision);
        Assert.Equal(12.5m, copy.PurchaseUnitPrice);
        Assert.True(copy.IsVariable);
        Assert.Null(copy.CurrentVersionId);
        Assert.Empty(copy.DomainEvents); // no purchase request for a copy (T5)
    }

    [Fact]
    public void A_production_copy_is_active_and_remembers_its_template()
    {
        var template = Project.Create("RADP-A102", "قالب", "زبون", null, 5, new DateOnly(2027, 1, 1));
        Assert.True(template.IsTemplate);

        var copy = Project.CreateProductionCopy(template, "PRD1-A102", "إنتاج", 3, new DateOnly(2027, 9, 1), 2);

        Assert.Equal(ProjectKind.Production, copy.Kind);
        Assert.Equal(template.Id, copy.SourceProjectId);
        Assert.Equal(2, copy.CopyNumber);
        Assert.Equal(ProjectStatus.Active, copy.Status);
        Assert.Equal("زبون", copy.Customer);
        Assert.Equal(3, copy.ProductionQuantity);
        copy.ClearSource();
        Assert.Null(copy.SourceProjectId);
        Assert.Equal(2, copy.CopyNumber);
    }
}
