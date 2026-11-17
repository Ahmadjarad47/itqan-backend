namespace Erp101.Domain.Production;

/// <summary>Rules over one component's route (all its operations).</summary>
public static class Routing
{
    /// <summary>R2: the next sequence, last + 10 (10 for the first).</summary>
    public static int NextSequence(IEnumerable<RoutingOperation> route) =>
        route.Select(o => o.Sequence).DefaultIfEmpty(0).Max() + RoutingOperation.SequenceStep;

    /// <summary>
    /// R6: a new operation starts the day after the route's last operation ends (today for the first) and lasts 3 days,
    /// as the front end's <c>createBlank</c>.
    /// </summary>
    public static (DateOnly Start, DateOnly Finish) DefaultWindow(IEnumerable<RoutingOperation> route, DateOnly today)
    {
        var last = route.OrderBy(o => o.Sequence).LastOrDefault();
        var start = last is null ? today : last.LatestFinish.AddDays(1);
        return (start, start.AddDays(2));
    }

    /// <summary>R14.</summary>
    public static PoolState StateOf(IReadOnlyCollection<RoutingOperation> route, DateOnly today) =>
        route.Count == 0 ? PoolState.Unplanned
        : route.All(o => o.Completed) ? PoolState.Done
        : route.Any(o => o.IsLateOn(today)) ? PoolState.Late
        : PoolState.Running;

    /// <summary>Average progress of the route, a completed operation counting as 100% (the pool's progress column).</summary>
    public static decimal Progress(IReadOnlyCollection<RoutingOperation> route) =>
        route.Count == 0 ? 0 : route.Average(o => o.Completed ? 100 : o.ProgressPercent);

    /// <summary>R9: the operations sent back when <paramref name="rejected"/> is rejected back to <paramref name="reworkSequence"/>.</summary>
    public static IEnumerable<RoutingOperation> ReworkScope(IEnumerable<RoutingOperation> route, RoutingOperation rejected, int reworkSequence) =>
        route.Where(o => o.Sequence >= reworkSequence && o.Id != rejected.Id);

    /// <summary>R9: the target must be an operation of the same route, not after the rejected one.</summary>
    public static bool IsValidReworkTarget(IEnumerable<RoutingOperation> route, RoutingOperation rejected, int reworkSequence) =>
        reworkSequence <= rejected.Sequence && route.Any(o => o.Sequence == reworkSequence);
}
