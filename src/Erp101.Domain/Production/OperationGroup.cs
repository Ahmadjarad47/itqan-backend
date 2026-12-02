using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// Consecutive operations of one component done at the same outside party, priced together (spec 12, L10, L11). The members are the
/// operations whose <see cref="RoutingOperation.GroupId"/> is this group's id; their own costs give way to <see cref="UnitCost"/>.
/// </summary>
public sealed class OperationGroup : AuditableEntity
{
    private OperationGroup() { }

    private OperationGroup(Guid id) : base(id) { }

    public Guid NodeId { get; private set; }

    /// <summary>Cost of one unit of the component for the whole group.</summary>
    public decimal UnitCost { get; private set; }

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static OperationGroup Create(Guid nodeId, decimal unitCost, Guid? id = null)
    {
        var group = id is { } fixedId ? new OperationGroup(fixedId) : new OperationGroup();
        group.NodeId = nodeId;
        group.SetUnitCost(unitCost);
        return group;
    }

    public void SetUnitCost(decimal unitCost)
    {
        if (unitCost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitCost), "Cost cannot be negative.");
        }

        UnitCost = unitCost;
    }
}
