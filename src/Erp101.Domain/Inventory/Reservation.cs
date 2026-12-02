using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// What a production order needs of one product card and how much of it is held (spec 13, C19). Part of the <see cref="ProductionOrder"/>
/// aggregate. The held quantity (<see cref="Hold"/>) is also in <see cref="Material.Reserved"/>, which the order handlers keep in step.
/// </summary>
public sealed class Reservation : AuditableEntity
{
    private Reservation() { }

    internal Reservation(Guid orderId, Guid materialId, decimal required)
    {
        OrderId = orderId;
        MaterialId = materialId;
        Required = required;
    }

    public Guid OrderId { get; private set; }

    public Guid MaterialId { get; private set; }

    public decimal Required { get; private set; }

    /// <summary>Everything ever taken from the free stock for this order.</summary>
    public decimal Reserved { get; private set; }

    /// <summary>C24: issued to the order.</summary>
    public decimal Consumed { get; private set; }

    /// <summary>C26: given back to the free stock.</summary>
    public decimal Released { get; private set; }

    /// <summary>What is still held now.</summary>
    public decimal Hold => Math.Max(0, Reserved - Consumed - Released);

    /// <summary>The part of the requirement the stock could not cover.</summary>
    public decimal Missing => Math.Max(0, Required - Reserved);

    /// <summary>Takes <paramref name="amount"/> (at most what is missing) into the hold. Returns what was taken.</summary>
    internal decimal Reserve(decimal amount)
    {
        var taken = Math.Min(Math.Max(0, amount), Missing);
        Reserved += taken;
        return taken;
    }

    /// <summary>C24: the order took <paramref name="amount"/>. Returns how much of it came out of the hold.</summary>
    internal decimal Consume(decimal amount)
    {
        var before = Hold;
        Consumed += amount;
        return before - Hold;
    }

    /// <summary>C26: gives the rest of the hold back. Returns it.</summary>
    internal decimal ReleaseHold()
    {
        var hold = Hold;
        Released += hold;
        return hold;
    }
}
