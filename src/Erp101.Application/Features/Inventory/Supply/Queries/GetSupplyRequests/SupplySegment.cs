namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

/// <summary>The tabs of the supply-request screen. Sent as kebab-case text.</summary>
public enum SupplySegment
{
    All = 0,

    /// <summary>Quality control is not done yet and has not refused the goods.</summary>
    Open = 1,

    /// <summary>Passed quality control, not yet received into the warehouse.</summary>
    Awaiting = 2,

    /// <summary>Past its ETA (until delivery) and not yet received.</summary>
    Late = 3,

    /// <summary>Refused by quality control.</summary>
    Rejected = 4,

    /// <summary>Received into the warehouse.</summary>
    Received = 5,

    /// <summary>Everything not yet received.</summary>
    Pending = 6,
}
