using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>
/// One supplier's share of the request. <paramref name="EtaDriftDays"/> is the revised date minus the planned one;
/// <paramref name="Delayed"/> means the goods are still on their way past the (revised) date.
/// </summary>
public sealed record PurchaseAwardResponse(
    Guid Id,
    Guid QuoteId,
    Guid SupplierId,
    string SupplierName,
    decimal Quantity,
    decimal UnitPrice,
    string? PoNumber,
    DateOnly? PoDate,
    string PoNote,
    DateOnly? Eta,
    DateOnly? RevisedEta,
    int EtaDriftDays,
    bool Delayed,
    DateOnly? ArrivedOn,
    string ArrivalNote,
    QualityResult? QualityResult,
    DateOnly? QualityDate,
    string QualityNote,
    string CorrectiveAction,
    DateOnly? ReceivedOn);
