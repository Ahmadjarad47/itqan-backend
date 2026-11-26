namespace Erp101.Domain.Tasks;

/// <summary>What a task executes: a routing operation, a purchase stage, or free work.</summary>
public enum WorkTaskKind
{
    Operation = 0,
    Purchase = 1,
    Custom = 2,
}
