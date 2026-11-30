using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>
/// The supplier awards of a request. The request's SupplierId, UnitPrice, Eta, RevisedEta and QualityResult are summaries of
/// them (see <see cref="Summarize"/>), so lists and reports read one row. Rules (T#): docs/modules/11-procurement-tracking.md §4.
/// </summary>
public sealed partial class PurchaseRequest
{
    private readonly List<PurchaseAward> _awards = [];
    private readonly List<EtaRevision> _etaRevisions = [];

    public IReadOnlyCollection<PurchaseAward> Awards => _awards.AsReadOnly();

    public IReadOnlyCollection<EtaRevision> EtaRevisions => _etaRevisions.AsReadOnly();

    /// <summary>T12: what the awards do not cover yet; 0 without awards.</summary>
    public decimal UncoveredQuantity => _awards.Count == 0 ? 0 : Math.Max(0, Quantity - _awards.Sum(a => a.Quantity));

    public bool HasReceipts => _awards.Any(a => a.ReceivedOn is not null);

    /// <summary>T23: the average price of what was received, weighted by quantity.</summary>
    public decimal? ReceivedUnitPrice
    {
        get
        {
            var received = _awards.Where(a => a.ReceivedOn is not null).ToList();
            return received.Count == 0 ? null : Math.Round(received.Sum(a => a.Quantity * PriceOf(a)) / received.Sum(a => a.Quantity), 4);
        }
    }

    public decimal PriceOf(PurchaseAward award) => _quotes.Single(q => q.Id == award.QuoteId).UnitPrice;

    /// <summary>T12, T16: replaces the whole list of awards. A kept quote keeps its order, dates and checks.</summary>
    public Result SetAwards(IReadOnlyList<AwardLine> lines)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        if (lines.Select(l => l.QuoteId).Distinct().Count() != lines.Count)
        {
            return PurchaseErrors.AwardQuantity("لا يُرسّى العرض الواحد مرتين.");
        }

        foreach (var line in lines)
        {
            var quote = _quotes.SingleOrDefault(q => q.Id == line.QuoteId);
            if (quote is null)
            {
                return PurchaseErrors.QuoteNotFound;
            }

            // A kept award may stand above the offer only when it was migrated that way; it stays valid while unchanged.
            var unchanged = _awards.Any(a => a.QuoteId == line.QuoteId && a.Quantity == line.Quantity);
            if (line.Quantity <= 0 || (!unchanged && line.Quantity > quote.OfferedQuantity))
            {
                return PurchaseErrors.AwardQuantity("كمية الترسية يجب أن تكون أكبر من صفر ولا تتجاوز الكمية المعروضة.");
            }
        }

        if (lines.Sum(l => l.Quantity) > Quantity)
        {
            return PurchaseErrors.AwardQuantity("مجموع كميات الترسية يتجاوز كمية الطلب.");
        }

        var removed = _awards.Where(a => lines.All(l => l.QuoteId != a.QuoteId)).ToList();
        var resized = _awards.Where(a => lines.Any(l => l.QuoteId == a.QuoteId && l.Quantity != a.Quantity)).ToList();
        var added = lines.Where(l => _awards.All(a => a.QuoteId != l.QuoteId)).ToList();

        if (removed.Concat(resized).Any(a => a.ReceivedOn is not null))
        {
            return PurchaseErrors.Received;
        }

        if (OrdersLocked && removed.Count + resized.Count + added.Count > 0)
        {
            return PurchaseErrors.OrderIssued;
        }

        if (lines.Count == 0 && IsCompletedNotSkipped(PurchaseStageKey.McdmDecision))
        {
            return PurchaseErrors.StageBlocked("مرحلة القرار منجزة، لا يمكن حذف كل الترسيات.");
        }

        var first = _awards.Count == 0;
        var (eta, revisedEta, quality, corrective) = (Eta, RevisedEta, QualityResult, CorrectiveAction);
        _awards.RemoveAll(removed.Contains);
        foreach (var award in resized)
        {
            award.Quantity = lines.Single(l => l.QuoteId == award.QuoteId).Quantity;
        }

        foreach (var line in added)
        {
            var supplierId = _quotes.Single(q => q.Id == line.QuoteId).SupplierId;
            var award = new PurchaseAward(Id, line.QuoteId, supplierId, line.Quantity);
            if (first)
            {
                // T25: what was recorded on the request moves to the first award.
                (award.Eta, award.RevisedEta, award.QualityResult, award.CorrectiveAction) = (eta, revisedEta, quality, corrective);
                first = false;
            }

            _awards.Add(award);
        }

        if (_awards.Count == 0 && removed.Count > 0)
        {
            (SupplierId, UnitPrice, Eta, RevisedEta, QualityResult, CorrectiveAction) = (null, null, null, null, null, string.Empty);
        }

        return Changed();
    }

    /// <summary>T15: the first save gives the number; later saves change only the date and the note.</summary>
    public Result SetOrder(Guid awardId, string newNumber, DateOnly date, string note)
    {
        var award = OpenAward(awardId);
        if (award.IsFailure)
        {
            return award.Error;
        }

        award.Value.PoNumber ??= newNumber;
        award.Value.PoDate = date;
        award.Value.PoNote = note.Trim();
        return Changed();
    }

    /// <summary>T17: the ETA of one award. A change of the revised date is recorded with its reason.</summary>
    public Result SetAwardEta(Guid awardId, DateOnly eta, DateOnly? revisedEta, string? reason)
    {
        var award = OpenAward(awardId);
        if (award.IsFailure)
        {
            return award.Error;
        }

        var checkedEta = CheckEta(award.Value.Id, award.Value.Eta, award.Value.RevisedEta, eta, revisedEta, reason);
        if (checkedEta.IsFailure)
        {
            return checkedEta;
        }

        award.Value.Eta = eta;
        award.Value.RevisedEta = revisedEta;
        return Changed();
    }

    /// <summary>T19. A null date clears the arrival.</summary>
    public Result SetArrival(Guid awardId, DateOnly? date, string note)
    {
        var award = OpenAward(awardId);
        if (award.IsFailure)
        {
            return award.Error;
        }

        if (date is null && (award.Value.QualityResult is not null || IsCompletedNotSkipped(PurchaseStageKey.Delivered)))
        {
            return PurchaseErrors.StageBlocked("لا يُحذف تاريخ الوصول بعد فحص الجودة أو إنجاز مرحلة التسليم.");
        }

        award.Value.ArrivedOn = date;
        award.Value.ArrivalNote = note.Trim();
        return Changed();
    }

    /// <summary>T19: the check needs the arrival unless the delivery stage was skipped. A null result clears it.</summary>
    public Result SetAwardQuality(Guid awardId, QualityResult? result, DateOnly? date, string note, string correctiveAction, DateOnly today)
    {
        var award = OpenAward(awardId);
        if (award.IsFailure)
        {
            return award.Error;
        }

        if (result is not null && award.Value.ArrivedOn is null && !Stage(PurchaseStageKey.Delivered).Skipped)
        {
            return PurchaseErrors.StageBlocked("سجّل تاريخ وصول البضاعة أولاً.");
        }

        if (result is Procurement.QualityResult.Failed && string.IsNullOrWhiteSpace(correctiveAction))
        {
            return PurchaseErrors.CorrectiveActionRequired;
        }

        if (result is null && IsCompletedNotSkipped(PurchaseStageKey.QualityControl))
        {
            return PurchaseErrors.StageBlocked("مرحلة مراقبة الجودة منجزة، لا يمكن حذف النتيجة.");
        }

        award.Value.QualityResult = result;
        award.Value.QualityDate = result is null ? null : date ?? today;
        award.Value.QualityNote = note.Trim();
        award.Value.CorrectiveAction = result is Procurement.QualityResult.Failed ? correctiveAction.Trim() : string.Empty;
        return Changed();
    }

    /// <summary>T20: marks an award received. The caller moves the stock in the same save.</summary>
    public Result<PurchaseAward> Receive(Guid awardId, DateOnly date)
    {
        var award = OpenAward(awardId);
        if (award.IsFailure)
        {
            return award.Error;
        }

        if (WarehouseId is null)
        {
            return PurchaseErrors.StageBlocked("حدد المستودع المستلِم للطلب أولاً.");
        }

        if (award.Value.ArrivedOn is null && !Stage(PurchaseStageKey.Delivered).Skipped)
        {
            return PurchaseErrors.StageBlocked("سجّل تاريخ وصول البضاعة أولاً.");
        }

        if (award.Value.QualityResult == Procurement.QualityResult.Failed
            || (award.Value.QualityResult is null && !Stage(PurchaseStageKey.QualityControl).Skipped))
        {
            return PurchaseErrors.StageBlocked("لا يُستلم إلا المنتج ذو نتيجة الجودة الإيجابية.");
        }

        var received = award.Value;
        received.ReceivedOn = date;
        Changed();
        return received;
    }

    /// <summary>T16: the awards are fixed while the PO stage is done.</summary>
    private bool OrdersLocked => IsCompletedNotSkipped(PurchaseStageKey.PoCreated) && _awards.Any(a => a.PoNumber is not null);

    private bool IsCompletedNotSkipped(PurchaseStageKey key) => Stage(key) is { Done: true, Skipped: false };

    private Result<PurchaseAward> OpenAward(Guid awardId)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var award = _awards.SingleOrDefault(a => a.Id == awardId);
        return award is null ? PurchaseErrors.AwardNotFound
            : award.ReceivedOn is not null ? PurchaseErrors.Received
            : award;
    }

    /// <summary>T17: the planned date is fixed once the lead-time stage is done; a revised date needs a reason.</summary>
    private Result CheckEta(Guid? awardId, DateOnly? eta, DateOnly? revisedEta, DateOnly? newEta, DateOnly? newRevised, string? reason)
    {
        if (newEta != eta && eta is not null && IsCompletedNotSkipped(PurchaseStageKey.LeadTime))
        {
            return PurchaseErrors.EtaLocked;
        }

        if (newRevised != revisedEta)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return PurchaseErrors.EtaReasonRequired;
            }

            _etaRevisions.Add(new EtaRevision(Id, awardId, revisedEta ?? eta, newRevised ?? newEta, reason));
        }

        return Result.Success();
    }

    private Result Changed()
    {
        CompleteDeliveryStages();
        Summarize();
        Revision++;
        return Result.Success();
    }

    /// <summary>T21: the three delivery stages complete themselves once every award finished that step, in stage order.</summary>
    private void CompleteDeliveryStages()
    {
        if (_awards.Count == 0)
        {
            return;
        }

        AutoComplete(PurchaseStageKey.Delivered, _awards.Select(a => a.ArrivedOn ?? a.ReceivedOn));
        AutoComplete(PurchaseStageKey.QualityControl, _awards.Select(a => a.QualityResult == Procurement.QualityResult.Passed ? a.QualityDate ?? a.ReceivedOn : a.ReceivedOn));
        AutoComplete(PurchaseStageKey.WarehouseReceipt, _awards.Select(a => a.ReceivedOn));
    }

    private void AutoComplete(PurchaseStageKey key, IEnumerable<DateOnly?> dates)
    {
        var all = dates.ToList();
        var stage = Stage(key);
        if (!stage.Done && Stage(key - 1).Done && all.All(d => d is not null))
        {
            stage.Apply(true, all.Max(), stage.StartDate, stage.Note, skipped: false);
        }
    }

    /// <summary>
    /// The supplier is the one with the largest award and the price the awards' weighted average. The ETA pair is that of the
    /// earliest award still on its way (else the latest of all), so "late" means any award is late (T18).
    /// </summary>
    private void Summarize()
    {
        if (_awards.Count == 0)
        {
            return;
        }

        SupplierId = _awards.OrderByDescending(a => a.Quantity).ThenBy(a => a.Id).First().SupplierId;
        UnitPrice = Math.Round(_awards.Sum(a => a.Quantity * PriceOf(a)) / _awards.Sum(a => a.Quantity), 4);

        var pivot = _awards.Where(a => a.ArrivedOn is null && a.ReceivedOn is null && a.DueDate is not null).MinBy(a => a.DueDate)
            ?? _awards.Where(a => a.DueDate is not null).MaxBy(a => a.DueDate);
        (Eta, RevisedEta) = (pivot?.Eta, pivot?.RevisedEta);

        QualityResult = _awards.Any(a => a.QualityResult == Procurement.QualityResult.Failed) ? Procurement.QualityResult.Failed
            : _awards.All(a => a.QualityResult == Procurement.QualityResult.Passed) ? Procurement.QualityResult.Passed
            : null;
        CorrectiveAction = _awards.FirstOrDefault(a => a.CorrectiveAction.Length > 0)?.CorrectiveAction ?? string.Empty;
    }
}
