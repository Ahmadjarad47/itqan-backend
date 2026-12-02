using Erp101.Domain.Organization;

namespace Erp101.Domain.UnitTests.Organization;

public sealed class ProjectModelTests
{
    private const string Project = "A104";

    private static ProjectModel NewModel() => ProjectModel.Create(Guid.CreateVersion7(), "A104.2", "ثماني فوهات", "");

    [Fact]
    public void Suggested_code_follows_the_project_code_P7()
    {
        Assert.Equal("ATL-200.3", ProjectModel.SuggestCode("ATL-200", existingModels: 2));
    }

    [Fact]
    public void Units_are_numbered_after_the_highest_number_of_the_project_C15()
    {
        var model = NewModel();

        var added = model.AddUnits(3, Project, highestInProject: 4).Value;

        Assert.Equal(["A104_5", "A104_6", "A104_7"], added.Select(u => u.Serial));
        Assert.Equal([5, 6, 7], added.Select(u => u.Number));
        Assert.All(added, u => Assert.Equal(SerialUnitStatus.Planned, u.Status));
        Assert.All(added, u => Assert.Equal(model.Id, u.ModelId));
    }

    [Fact]
    public void Units_made_by_an_order_carry_its_id_and_status_C25()
    {
        var model = NewModel();
        var order = Guid.CreateVersion7();

        var added = model.AddUnits(2, Project, 0, SerialUnitStatus.InProduction, order).Value;

        Assert.All(added, u => Assert.Equal(SerialUnitStatus.InProduction, u.Status));
        Assert.All(added, u => Assert.Equal(order, u.ProductionOrderId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    [InlineData(-1)]
    public void Between_one_and_fifty_units_per_batch_P8(int count)
    {
        var result = NewModel().AddUnits(count, Project, 0);

        Assert.Equal(ProjectModelErrors.InvalidUnitCount, result.Error);
    }

    [Fact]
    public void Serials_do_not_depend_on_the_model_code_P9()
    {
        var model = NewModel();
        var first = model.AddUnits(1, Project, 0).Value[0];

        model.Update("A104.9", model.Name, model.Description);
        var second = model.AddUnits(1, Project, 1).Value[0];

        Assert.Equal("A104_1", first.Serial);
        Assert.Equal("A104_2", second.Serial);
    }

    [Fact]
    public void Every_unit_change_bumps_the_model_revision()
    {
        var model = NewModel();

        var unit = model.AddUnits(1, Project, 0).Value[0];
        model.UpdateUnit(unit.Id, SerialUnitStatus.Testing, " ملاحظة ");
        model.RemoveUnit(unit.Id);

        Assert.Equal(3, model.UnitsRevision);
    }

    [Fact]
    public void Updating_an_unknown_unit_fails()
    {
        var result = NewModel().UpdateUnit(Guid.CreateVersion7(), SerialUnitStatus.Delivered, "");

        Assert.Equal(ProjectModelErrors.UnitNotFound, result.Error);
    }

    [Fact]
    public void A_unit_status_and_note_are_updated_through_its_model_P11()
    {
        var model = NewModel();
        var unit = model.AddUnits(1, Project, 0).Value[0];

        model.UpdateUnit(unit.Id, SerialUnitStatus.Delivered, " سُلّمت ");

        Assert.Equal(SerialUnitStatus.Delivered, unit.Status);
        Assert.Equal("سُلّمت", unit.Note);
    }
}
