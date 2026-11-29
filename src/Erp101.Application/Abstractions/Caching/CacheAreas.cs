namespace Erp101.Application.Abstractions.Caching;

/// <summary>The areas of <see cref="IVersionedCache"/>.</summary>
public static class CacheAreas
{
    /// <summary>Anything stored for the inventory entities: cards, balances, movements, warehouses, requisitions.</summary>
    public const string Inventory = "inventory";

    /// <summary>Purchase requests with their supplier contacts and quotes. Editing a supplier card does not belong here.</summary>
    public const string Purchases = "purchases";
}
