using Erp101.Domain.Production;

namespace Erp101.Domain.UnitTests.Production;

/// <summary>Rule S1 of docs/modules/21-line-route-builder.md.</summary>
public sealed class StationOperationTests
{
    private static readonly Guid Station = Guid.CreateVersion7();

    [Fact]
    public void A_new_operation_keeps_its_station_place_and_trimmed_name()
    {
        var operation = StationOperation.Create(Station, 3, "  خراطة خشنة ", 20, 12);

        Assert.Equal(Station, operation.WorkstationId);
        Assert.Equal(3, operation.Order);
        Assert.Equal("خراطة خشنة", operation.Name);
        Assert.Equal(20, operation.SetupMinutes);
        Assert.Equal(12, operation.RunMinutesPerUnit);
    }

    [Fact]
    public void The_seed_gives_a_fixed_id()
    {
        var id = Guid.CreateVersion7();

        Assert.Equal(id, StationOperation.Create(Station, 1, "x", 15, 30, id).Id);
    }

    [Fact]
    public void Editing_changes_name_and_minutes_and_moving_changes_station_and_place()
    {
        var operation = StationOperation.Create(Station, 1, "x", 15, 30);
        var other = Guid.CreateVersion7();

        operation.Update("y", 5, 6);
        operation.MoveTo(other, 4);

        Assert.Equal(("y", 5m, 6m), (operation.Name, operation.SetupMinutes, operation.RunMinutesPerUnit));
        Assert.Equal((other, 4), (operation.WorkstationId, operation.Order));
    }

    [Fact]
    public void Negative_minutes_are_impossible()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StationOperation.Create(Station, 1, "x", -1, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => StationOperation.Create(Station, 1, "x", 15, 30).Update("x", 15, -2));
    }
}
