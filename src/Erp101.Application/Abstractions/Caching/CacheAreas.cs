namespace Erp101.Application.Abstractions.Caching;

/// <summary>The areas of <see cref="IVersionedCache"/>.</summary>
public static class CacheAreas
{
    /// <summary>Anything stored for the inventory entities: cards, balances, movements, warehouses, requisitions.</summary>
    public const string Inventory = "inventory";

    /// <summary>Purchase requests with their supplier contacts and quotes. Editing a supplier card does not belong here.</summary>
    public const string Purchases = "purchases";

    /// <summary>Projects and their product trees (BOM nodes).</summary>
    public const string Organization = "organization";

    /// <summary>Routing operations, the production schedule. Renaming a node also touches it, since its rows show the node's name.</summary>
    public const string Production = "production";

    /// <summary>Work tasks with their progress and history. Task chat does not belong here.</summary>
    public const string Tasks = "tasks";
}
