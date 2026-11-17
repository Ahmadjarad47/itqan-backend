using Erp101.Domain.Organization;

namespace Erp101.Domain.UnitTests.Organization;

public sealed class ProjectTests
{
    private static Project NewProject() =>
        Project.Create(" ATL-200 ", "خط تعبئة", "معمل الشرق", programId: null, productionQuantity: 3, new DateOnly(2027, 2, 1));

    [Fact]
    public void A_new_project_starts_in_planning_and_announces_itself()
    {
        var project = NewProject();

        Assert.Equal("ATL-200", project.Code);
        Assert.Equal(ProjectStatus.Planning, project.Status);
        var created = Assert.IsType<ProjectCreated>(Assert.Single(project.DomainEvents));
        Assert.Equal(project.Id, created.ProjectId);
    }

    [Fact]
    public void Production_quantity_below_one_is_rejected_P3()
    {
        var project = NewProject();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            project.Update("x", "y", null, 0, new DateOnly(2027, 1, 1), ProjectStatus.Active));
    }

    [Fact]
    public void Any_status_may_follow_any_other()
    {
        var project = NewProject();

        project.Update("x", "y", null, 1, new DateOnly(2027, 1, 1), ProjectStatus.Completed);
        project.Update("x", "y", null, 1, new DateOnly(2027, 1, 1), ProjectStatus.Planning);

        Assert.Equal(ProjectStatus.Planning, project.Status);
    }

    [Theory]
    [InlineData(ProjectStatus.Planning, true)]
    [InlineData(ProjectStatus.Active, false)]
    [InlineData(ProjectStatus.OnHold, false)]
    [InlineData(ProjectStatus.Completed, false)]
    public void Only_a_project_in_planning_may_be_deleted_P6(ProjectStatus status, bool deletable)
    {
        var project = NewProject();
        project.Update(project.Name, project.Customer, null, 1, project.DueDate, status);

        var result = project.EnsureDeletable();

        Assert.Equal(deletable, result.IsSuccess);
        if (!deletable)
        {
            Assert.Equal(ProjectErrors.NotDeletable, result.Error);
        }
    }
}
