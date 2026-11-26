using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary><paramref name="Total"/> is unit price × the request's quantity + shipping; <paramref name="Chosen"/> marks the winning quote.</summary>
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
    bool Chosen);
