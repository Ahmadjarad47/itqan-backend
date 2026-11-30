namespace Erp101.Domain.Production;

/// <summary>What one produced unit costs at one routing operation, by source.</summary>
public readonly record struct OperationCost(decimal Labour, decimal Consumables, decimal Subcontract)
{
    public decimal Total => Labour + Consumables + Subcontract;
}
