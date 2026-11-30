using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>The editable part of a quote as sent by the client.</summary>
public sealed record PurchaseQuoteInput(
    decimal UnitPrice,
    int LeadTimeDays,
    decimal ShippingCost,
    string? PaymentTerms,
    string? Warranty,
    DateOnly? ValidUntil,
    DateOnly? ReceivedAt,
    ContactChannel Channel,
    string? Note,
    decimal? OfferedQuantity = null)
{
    public QuoteData ToData() =>
        new(UnitPrice, LeadTimeDays, ShippingCost, PaymentTerms ?? string.Empty, Warranty ?? string.Empty, ValidUntil, ReceivedAt, Channel, Note ?? string.Empty, OfferedQuantity);
}
