using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>Rules L10 to L13 over the groups of one component's route.</summary>
public static class OperationGroups
{
    /// <summary>
    /// L10: the operations can be one group when there are at least two, none is in a group already, none is done on the factory floor,
    /// they all name the same party, and they follow each other in the route (no other operation between them).
    /// </summary>
    public static Result CanGroup(IReadOnlyCollection<RoutingOperation> route, IReadOnlyCollection<Guid> operationIds)
    {
        var members = route.Where(o => operationIds.Contains(o.Id)).OrderBy(o => o.Sequence).ToList();
        if (members.Count < 2 || members.Count != operationIds.Count)
        {
            return OperationGroupErrors.TooFew;
        }

        if (members.Any(o => o.GroupId is not null))
        {
            return OperationGroupErrors.AlreadyGrouped;
        }

        if (!SamePlace(members))
        {
            return OperationGroupErrors.DifferentPlace;
        }

        var ordered = route.OrderBy(o => o.Sequence).ToList();
        var first = ordered.FindIndex(o => o.Id == members[0].Id);
        return members.Select((m, i) => ordered.ElementAtOrDefault(first + i)?.Id == m.Id).All(x => x)
            ? Result.Success()
            : OperationGroupErrors.NotConsecutive;
    }

    /// <summary>
    /// L12: the first group of the route that no longer meets L10 (an operation moved out, put in the middle, or changed place or party),
    /// or null when every group is still sound.
    /// </summary>
    public static Guid? FirstBroken(IReadOnlyCollection<RoutingOperation> route)
    {
        var ordered = route.OrderBy(o => o.Sequence).ToList();
        foreach (var group in ordered.Where(o => o.GroupId is not null).GroupBy(o => o.GroupId!.Value))
        {
            var members = group.ToList();
            var first = ordered.FindIndex(o => o.Id == members[0].Id);
            var contiguous = members.Select((m, i) => ordered.ElementAtOrDefault(first + i)?.Id == m.Id).All(x => x);
            if (members.Count < 2 || !contiguous || !SamePlace(members))
            {
                return group.Key;
            }
        }

        return null;
    }

    /// <summary>The earliest hand-over and the latest finish of a group's members (L11).</summary>
    public static (DateOnly Start, DateOnly Finish) Window(IEnumerable<RoutingOperation> members) =>
        (members.Min(o => o.EarliestStart), members.Max(o => o.LatestFinish));

    private static bool SamePlace(IReadOnlyCollection<RoutingOperation> members) =>
        members.All(o => o.Location != OperationLocation.Internal)
        && members.Select(o => o.Subcontractor.Trim().ToUpperInvariant()).Distinct().Count() == 1;
}
