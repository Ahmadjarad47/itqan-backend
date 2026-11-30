using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>A price quotation from one supplier. Part of its <see cref="PurchaseRequest"/>.</summary>
public sealed class SupplierQuote : Entity
{
    public const int TermsMaxLength = 300;
    public const int NoteMaxLength = 500;

    private SupplierQuote() { }

    internal SupplierQuote(Guid requestId, Guid supplierId, QuoteData data, decimal requestQuantity)
    {
        RequestId = requestId;
        SupplierId = supplierId;
        OfferedQuantity = requestQuantity;
        Apply(data);
    }

    public Guid RequestId { get; private set; }

    public Guid SupplierId { get; private set; }

    public decimal UnitPrice { get; private set; }

    /// <summary>T10: how much this supplier can deliver.</summary>
    public decimal OfferedQuantity { get; private set; }

    public int LeadTimeDays { get; private set; }

    /// <summary>Shipping and extra charges for the whole order.</summary>
    public decimal ShippingCost { get; private set; }

    public string PaymentTerms { get; private set; } = string.Empty;

    public string Warranty { get; private set; } = string.Empty;

    public DateOnly? ValidUntil { get; private set; }

    public DateOnly? ReceivedAt { get; private set; }

    public ContactChannel Channel { get; private set; }

    public string Note { get; private set; } = string.Empty;

    /// <summary>T10: landed cost of the offered quantity.</summary>
    public decimal Total => (UnitPrice * OfferedQuantity) + ShippingCost;

    internal void Apply(QuoteData data)
    {
        if (data.UnitPrice < 0 || data.ShippingCost < 0 || data.LeadTimeDays < 0 || data.OfferedQuantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(data), "Prices and lead time cannot be negative.");
        }

        UnitPrice = data.UnitPrice;
        OfferedQuantity = data.OfferedQuantity ?? OfferedQuantity;
        LeadTimeDays = data.LeadTimeDays;
        ShippingCost = data.ShippingCost;
        PaymentTerms = data.PaymentTerms.Trim();
        Warranty = data.Warranty.Trim();
        ValidUntil = data.ValidUntil;
        ReceivedAt = data.ReceivedAt;
        Channel = data.Channel;
        Note = data.Note.Trim();
    }
}
