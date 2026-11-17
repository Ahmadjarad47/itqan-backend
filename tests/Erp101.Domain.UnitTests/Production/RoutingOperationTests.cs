using Erp101.Domain.Production;

namespace Erp101.Domain.UnitTests.Production;

public sealed class RoutingOperationTests
{
    private static readonly DateOnly Today = new(2026, 11, 17);

    private static OperationPlan Plan(int sequence, DateOnly? start = null, DateOnly? finish = null) => new(
        sequence, $"عملية {sequence}", "", OperationLocation.Internal, null, null, 0, "", 0,
        start ?? Today, finish ?? Today.AddDays(2), 8, 15, 30, "");

    private static RoutingOperation Op(int sequence, DateOnly? start = null, DateOnly? finish = null) =>
        RoutingOperation.Create(Guid.CreateVersion7(), Plan(sequence, start, finish));

    [Fact]
    public void Start_must_not_be_after_finish_R3()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Op(10, Today.AddDays(3), Today));
    }

    [Fact]
    public void New_operations_follow_the_last_one_R2_R6()
    {
        Assert.Equal(10, Routing.NextSequence([]));
        Assert.Equal((Today, Today.AddDays(2)), Routing.DefaultWindow([], Today));

        RoutingOperation[] route = [Op(10, Today, Today.AddDays(4)), Op(20, Today.AddDays(5), Today.AddDays(9))];

        Assert.Equal(30, Routing.NextSequence(route));
        Assert.Equal((Today.AddDays(10), Today.AddDays(12)), Routing.DefaultWindow(route, Today));
    }

    [Fact]
    public void Completing_after_the_latest_finish_is_late_and_undoing_clears_the_finish_R7()
    {
        var op = Op(10, Today.AddDays(-5), Today.AddDays(-1));
        op.UpdateProgress(ProgressMode.Percent, 40, 0, 3, onTime: true, "");

        op.SetCompleted(true, actualFinish: null, Today);

        Assert.True(op.Completed);
        Assert.Equal(100, op.ProgressPercent);
        Assert.Equal(Today, op.ActualFinish);
        Assert.False(op.OnTime);

        op.SetCompleted(false, null, Today);
        Assert.False(op.Completed);
        Assert.Null(op.ActualFinish);
    }

    [Fact]
    public void Completing_by_the_latest_finish_is_on_time_R7()
    {
        var op = Op(10, Today.AddDays(-5), Today.AddDays(1));

        op.SetCompleted(true, actualFinish: Today.AddDays(-1), Today);

        Assert.True(op.OnTime);
        Assert.Equal(Today.AddDays(-1), op.ActualFinish);
    }

    [Fact]
    public void Back_on_time_clears_the_delay_reason()
    {
        var op = Op(10);
        op.UpdateProgress(ProgressMode.Percent, 20, 0, 1, onTime: false, "صيانة المكبس");
        Assert.Equal("صيانة المكبس", op.DelayReason);

        op.UpdateProgress(ProgressMode.Percent, 30, 0, 2, onTime: true, "صيانة المكبس");
        Assert.Equal(string.Empty, op.DelayReason);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Progress_is_a_percentage_R4(decimal percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Op(10).UpdateProgress(ProgressMode.Percent, percent, 0, 0, true, ""));
    }

    [Fact]
    public void Quality_rejection_sends_the_route_back_from_the_target_R9()
    {
        var first = Op(10);
        var second = Op(20);
        var third = Op(30);
        RoutingOperation[] route = [first, second, third];
        foreach (var op in route)
        {
            op.UpdateProgress(ProgressMode.Percent, 90, 0, 1, true, "");
            op.SetCompleted(true, null, Today);
        }

        Assert.False(Routing.IsValidReworkTarget(route, third, 40));
        Assert.False(Routing.IsValidReworkTarget(route, second, 30)); // after the rejected one
        Assert.True(Routing.IsValidReworkTarget(route, third, 20));

        third.RejectQuality(20, "انحراف بالأبعاد");
        foreach (var op in Routing.ReworkScope(route, third, 20))
        {
            op.SendBackForRework();
        }

        Assert.True(first.Completed);
        Assert.Equal(100, first.ProgressPercent);
        Assert.False(second.Completed);
        Assert.Equal(50, second.ProgressPercent);
        Assert.Null(second.ActualFinish);
        Assert.False(third.Completed);
        Assert.Equal(QcStatus.Rejected, third.QcStatus);
        Assert.Equal(20, third.ReworkSequence);

        third.PassQuality();
        Assert.Equal(QcStatus.Passed, third.QcStatus);
        Assert.Null(third.ReworkSequence);
    }

    [Fact]
    public void Pool_state_of_a_route_R14()
    {
        var done = Op(10, Today.AddDays(-5), Today.AddDays(-1));
        done.SetCompleted(true, null, Today);
        var late = Op(20, Today.AddDays(-5), Today.AddDays(-1));
        var running = Op(30, Today, Today.AddDays(3));

        Assert.Equal(PoolState.Unplanned, Routing.StateOf([], Today));
        Assert.Equal(PoolState.Done, Routing.StateOf([done], Today));
        Assert.Equal(PoolState.Late, Routing.StateOf([done, late, running], Today));
        Assert.Equal(PoolState.Running, Routing.StateOf([done, running], Today));
        Assert.Equal(50, Routing.Progress([done, running]));
    }

    [Fact]
    public void Inputs_change_the_revision()
    {
        var op = Op(10);
        var before = op.InputsRevision;

        op.SetInputs([(OperationInputKind.Component, Guid.CreateVersion7(), 4)]);

        Assert.Equal(before + 1, op.InputsRevision);
        Assert.Single(op.Inputs);
        Assert.Throws<ArgumentOutOfRangeException>(() => op.SetInputs([(OperationInputKind.Component, Guid.CreateVersion7(), 0)]));
    }
}
