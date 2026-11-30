using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>
/// <paramref name="Total"/> is unit price × the offered quantity + shipping; <paramref name="Full"/>: the offer covers the whole request;
/// <paramref name="AwardedQuantity"/> is set on the quotes that got a share.
/// </summary>
public sealed record PurchaseQuoteResponse(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    decimal UnitPrice,
    int LeadTimeDays,
    decimal ShippingCost,
    string PaymentTerms,
    string Warranty,
    DateOnly? ValidUntil,
    DateOnly? ReceivedAt,
    ContactChannel Channel,
    string Note,
    decimal Total,
    decimal OfferedQuantity,
    bool Full,
    decimal? AwardedQuantity);
