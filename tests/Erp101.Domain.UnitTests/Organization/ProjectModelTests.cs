using Erp101.Domain.Organization;

namespace Erp101.Domain.UnitTests.Organization;

public sealed class ProjectModelTests
{
    private static ProjectModel NewModel() => ProjectModel.Create(Guid.CreateVersion7(), "ATL-200.2", "ثماني فوهات", "");

    [Fact]
    public void Suggested_code_follows_the_project_code_P7()
    {
        Assert.Equal("ATL-200.3", ProjectModel.SuggestCode("ATL-200", existingModels: 2));
    }

    [Fact]
    public void Units_are_numbered_after_the_highest_existing_one_P8()
    {
        var model = NewModel();

        model.AddUnits(2);
        var added = model.AddUnits(3).Value;

        Assert.Equal(["ATL-200.2-3", "ATL-200.2-4", "ATL-200.2-5"], added.Select(u => u.Serial));
        Assert.All(added, u => Assert.Equal(SerialUnitStatus.Planned, u.Status));
        Assert.All(added, u => Assert.Equal(model.Id, u.ModelId));
    }

    [Fact]
    public void A_removed_number_is_not_reused_P8()
    {
        var model = NewModel();
        var units = model.AddUnits(5).Value;

        model.RemoveUnit(units[3].Id); // -4
        var next = Assert.Single(model.AddUnits(1).Value);

        Assert.Equal("ATL-200.2-6", next.Serial);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    [InlineData(-1)]
    public void Between_one_and_fifty_units_per_batch_P8(int count)
    {
        var result = NewModel().AddUnits(count);

        Assert.Equal(ProjectModelErrors.InvalidUnitCount, result.Error);
    }

    [Fact]
    public void Serials_keep_their_prefix_when_the_model_code_changes_P9()
    {
        var model = NewModel();
        var first = model.AddUnits(1).Value[0];

        model.Update("ATL-200.9", model.Name, model.Description);
        var second = model.AddUnits(1).Value[0];

        Assert.Equal("ATL-200.2-1", first.Serial);
        Assert.Equal("ATL-200.9-2", second.Serial);
    }

    [Fact]
    public void Every_unit_change_bumps_the_model_revision()
    {
        var model = NewModel();

        var unit = model.AddUnits(1).Value[0];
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
        var unit = model.AddUnits(1).Value[0];

        model.UpdateUnit(unit.Id, SerialUnitStatus.Delivered, " سُلّمت ");

        Assert.Equal(SerialUnitStatus.Delivered, unit.Status);
        Assert.Equal("سُلّمت", unit.Note);
    }
}
