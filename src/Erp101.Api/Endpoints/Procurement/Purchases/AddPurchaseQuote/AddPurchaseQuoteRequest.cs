using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Procurement;

namespace Erp101.Api.Endpoints.Procurement.Purchases.AddPurchaseQuote;

public sealed record AddPurchaseQuoteRequest(
    Guid SupplierId,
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
    public PurchaseQuoteInput ToInput() => new(UnitPrice, LeadTimeDays, ShippingCost, PaymentTerms, Warranty, ValidUntil, ReceivedAt, Channel, Note, OfferedQuantity);
}
