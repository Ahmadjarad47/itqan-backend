using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.OperationGroups.Common;

internal static class OperationGroupMapping
{
    /// <summary>The group with its members (the operations of its component's route that carry its id).</summary>
    public static OperationGroupResponse ToResponse(this OperationGroup group, IEnumerable<RoutingOperation> route)
    {
        var members = route.Where(o => o.GroupId == group.Id).OrderBy(o => o.Sequence).ToList();
        var (start, finish) = members.Count == 0 ? (default, default) : Erp101.Domain.Production.OperationGroups.Window(members);
        return new(group.Id, group.NodeId, group.UnitCost, [.. members.Select(o => o.Id)], start, finish, group.Version);
    }
}
