using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>
/// The share of a request given to one quote (ترسية): its quantity, purchase order, ETA, arrival, quality check and receipt.
/// Part of its <see cref="PurchaseRequest"/>. Rule numbers (T#) refer to docs/modules/11-procurement-tracking.md §4.
/// </summary>
public sealed class PurchaseAward : Entity
{
    public const int NoteMaxLength = 1000;

    private PurchaseAward() { }

    internal PurchaseAward(Guid requestId, Guid quoteId, Guid supplierId, decimal quantity)
    {
        RequestId = requestId;
        QuoteId = quoteId;
        SupplierId = supplierId;
        Quantity = quantity;
    }

    public Guid RequestId { get; private set; }

    public Guid QuoteId { get; private set; }

    /// <summary>The quote's supplier, kept here so lists can filter on it.</summary>
    public Guid SupplierId { get; private set; }

    public decimal Quantity { get; internal set; }

    /// <summary>T15: PO-YYYY-NNN, given once.</summary>
    public string? PoNumber { get; internal set; }

    public DateOnly? PoDate { get; internal set; }

    public string PoNote { get; internal set; } = string.Empty;

    public DateOnly? Eta { get; internal set; }

    public DateOnly? RevisedEta { get; internal set; }

    public DateOnly? ArrivedOn { get; internal set; }

    public string ArrivalNote { get; internal set; } = string.Empty;

    public QualityResult? QualityResult { get; internal set; }

    public DateOnly? QualityDate { get; internal set; }

    public string QualityNote { get; internal set; } = string.Empty;

    public string CorrectiveAction { get; internal set; } = string.Empty;

    /// <summary>T20: set when the goods went into stock; the award is then frozen.</summary>
    public DateOnly? ReceivedOn { get; internal set; }

    /// <summary>T18: the date delay is measured against.</summary>
    public DateOnly? DueDate => RevisedEta ?? Eta;

    public bool IsDelayedOn(DateOnly today) => ArrivedOn is null && ReceivedOn is null && DueDate is { } due && due < today;
}
