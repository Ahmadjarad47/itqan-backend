namespace Erp101.Domain.Procurement;

/// <summary>The editable part of a quote (the supplier is chosen when it is added).</summary>
public sealed record QuoteData(
    decimal UnitPrice,
    int LeadTimeDays,
    decimal ShippingCost,
    string PaymentTerms,
    string Warranty,
    DateOnly? ValidUntil,
    DateOnly? ReceivedAt,
    ContactChannel Channel,
    string Note,
    decimal? OfferedQuantity = null);
