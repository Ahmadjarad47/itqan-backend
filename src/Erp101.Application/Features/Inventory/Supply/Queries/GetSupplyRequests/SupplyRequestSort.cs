namespace Erp101.Application.Features.Inventory.Supply.Queries.GetSupplyRequests;

/// <summary>The order of the supply-request table. Sent as kebab-case text.</summary>
public enum SupplyRequestSort
{
    /// <summary>Newest number first.</summary>
    Number = 0,

    /// <summary>Closest ETA first; requests without one last.</summary>
    Eta = 1,

    /// <summary>Urgent first.</summary>
    Priority = 2,

    /// <summary>Furthest along first.</summary>
    Stage = 3,
}
