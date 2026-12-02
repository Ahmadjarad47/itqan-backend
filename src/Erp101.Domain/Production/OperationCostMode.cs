namespace Erp101.Domain.Production;

/// <summary>How an operation done on the factory floor is costed (spec 12, L7). Sent as text: hourly, lump.</summary>
public enum OperationCostMode
{
    /// <summary>By time: setup and run hours × (machine + worker rates), plus the consumables.</summary>
    Hourly = 0,

    /// <summary>One amount per unit that covers everything (machine, worker, consumables, overhead), worked out outside the system.</summary>
    Lump = 1,
}
