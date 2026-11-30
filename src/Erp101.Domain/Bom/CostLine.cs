namespace Erp101.Domain.Bom;

/// <summary>
/// The cost of one unit of a component. <paramref name="OwnMaterial"/> is its purchase price (when bought) plus the raw materials
/// assigned to it; <paramref name="ChildrenCost"/> its children times their quantities; <paramref name="OperationCost"/> its routing.
/// </summary>
public sealed record CostLine(Guid NodeId, decimal OwnMaterial, decimal ChildrenCost, decimal OperationCost)
{
    public decimal UnitCost => OwnMaterial + ChildrenCost + OperationCost;
}
