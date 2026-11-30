using System.Text.Json;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Domain.Procurement;

/// <summary>
/// A purchase request (طلب شراء) walking the 10 stages. Aggregate root of its stages, contacts and quotes (and the MCDM
/// matrix): every change goes through here and bumps <see cref="Revision"/>, so the request's version (ETag) covers them.
/// Once the warehouse receipt is done the request is frozen (R10). Rule numbers refer to docs/modules/06-procurement.md §4.
/// </summary>
public sealed partial class PurchaseRequest : AuditableEntity, ICustomizable
{
    public const int NumberMaxLength = 30;
    public const int TitleMaxLength = 200;
    public const int CorrectiveActionMaxLength = 1000;
    public const int StageCount = 10;

    /// <summary>The most contacts, and the most quotes, of one request.</summary>
    public const int MaxEntries = 50;

    private readonly List<PurchaseStage> _stages = [];
    private readonly List<SupplierContact> _contacts = [];
    private readonly List<SupplierQuote> _quotes = [];

    private PurchaseRequest() { }

    private PurchaseRequest(Guid id) : base(id) { }

    /// <summary>Custom field values keyed by definition id (spec 08). Descriptive, so a received (frozen) request can still change them.</summary>
    public IReadOnlyDictionary<string, JsonElement> CustomFields { get; private set; } = CustomFieldValues.None;

    public void SetCustomFields(IReadOnlyDictionary<string, JsonElement> values) => CustomFields = values;

    public string Number { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    /// <summary>Null for standalone and supply requests, and after the component or project was deleted (R12).</summary>
    public Guid? ProjectId { get; private set; }

    /// <summary>The component this request buys (one request per component).</summary>
    public Guid? NodeId { get; private set; }

    /// <summary>The warehouse card a supply request refills.</summary>
    public Guid? MaterialId { get; private set; }

    /// <summary>Destination warehouse of the receipt (R4).</summary>
    public Guid? WarehouseId { get; private set; }

    public decimal Quantity { get; private set; }

    public UnitOfMeasure Unit { get; private set; }

    public PurchasePriority Priority { get; private set; }

    /// <summary>With <see cref="UnitPrice"/>, a summary of the awards.</summary>
    public Guid? SupplierId { get; private set; }

    public decimal? UnitPrice { get; private set; }

    public DateOnly? Eta { get; private set; }

    public DateOnly? RevisedEta { get; private set; }

    public QualityResult? QualityResult { get; private set; }

    public string CorrectiveAction { get; private set; } = string.Empty;

    public McdmMatrix Mcdm { get; private set; } = McdmMatrix.Default;

    public int Revision { get; private set; }

    public IReadOnlyCollection<PurchaseStage> Stages => _stages.AsReadOnly();

    public IReadOnlyCollection<SupplierContact> Contacts => _contacts.AsReadOnly();

    public IReadOnlyCollection<SupplierQuote> Quotes => _quotes.AsReadOnly();

    public PurchaseKind Kind => NodeId is not null ? PurchaseKind.Component : MaterialId is not null ? PurchaseKind.Supply : PurchaseKind.Standalone;

    public bool IsStarted => _stages.Any(s => s.Done);

    public bool IsReceived => Stage(PurchaseStageKey.WarehouseReceipt).Done;

    /// <summary>Index of the first open stage; <see cref="StageCount"/> when the flow is complete.</summary>
    public int CurrentStageIndex
    {
        get
        {
            var open = _stages.OrderBy(s => s.Position).ToList().FindIndex(s => !s.Done);
            return open < 0 ? StageCount : open;
        }
    }

    public decimal Progress => _stages.Count(s => s.Done) * 100m / StageCount;

    public PurchaseStage Stage(PurchaseStageKey key) => _stages.Single(s => s.Key == key);

    /// <summary>
    /// Opens a request. A component request carries <paramref name="nodeId"/> and <paramref name="projectId"/>; a supply request
    /// <paramref name="materialId"/>; a standalone one neither. <paramref name="id"/> is only given by the seed.
    /// </summary>
    public static PurchaseRequest Open(string number, Guid? projectId, Guid? nodeId, Guid? materialId, PurchaseData data, Guid? id = null)
    {
        var request = id is { } fixedId ? new PurchaseRequest(fixedId) : new PurchaseRequest();
        request.Number = number.Trim();
        request.ProjectId = projectId;
        request.NodeId = nodeId;
        request.MaterialId = materialId;
        request.Apply(data);
        foreach (var key in Enum.GetValues<PurchaseStageKey>())
        {
            request._stages.Add(new PurchaseStage(request.Id, key));
        }

        return request;
    }

    public Result Update(PurchaseData data, string? etaRevisionReason = null)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        if (_awards.Count > 0)
        {
            // T25: the dates belong to the awards; sending the summary back unchanged (or nothing) is fine.
            if ((data.Eta is not null && data.Eta != Eta) || (data.RevisedEta is not null && data.RevisedEta != RevisedEta))
            {
                return PurchaseErrors.UseAward;
            }

            if (data.Quantity < _awards.Sum(a => a.Quantity))
            {
                return PurchaseErrors.AwardQuantity("كمية الطلب لا تقل عن مجموع كميات الترسية.");
            }

            Apply(data with { Eta = Eta, RevisedEta = RevisedEta });
        }
        else
        {
            if (data.Eta is null && Eta is not null && IsCompletedNotSkipped(PurchaseStageKey.LeadTime))
            {
                return PurchaseErrors.StageBlocked("مرحلة وقت التسليم منجزة، لا يمكن حذف الموعد المقدر.");
            }

            var checkedEta = CheckEta(null, Eta, RevisedEta, data.Eta, data.RevisedEta, etaRevisionReason);
            if (checkedEta.IsFailure)
            {
                return checkedEta;
            }

            Apply(data);
        }

        Revision++;
        return Result.Success();
    }

    /// <summary>
    /// R3 to R5 and R10. A null <paramref name="date"/>, <paramref name="startDate"/> or <paramref name="note"/> keeps the stored value;
    /// completing without a date uses <paramref name="today"/>; reopening keeps the date.
    /// </summary>
    public Result SetStage(PurchaseStageKey key, bool done, DateOnly? date, DateOnly? startDate, string? note, DateOnly today, bool skip = false)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var stage = Stage(key);
        var effectiveStart = startDate ?? stage.StartDate;
        if (done != stage.Done)
        {
            if (done)
            {
                if (key != PurchaseStageKey.TechnicalInfo && !Stage(key - 1).Done)
                {
                    return PurchaseErrors.StageOrder;
                }

                if (!skip && Blocker(key, effectiveStart) is { } reason)
                {
                    return PurchaseErrors.StageBlocked(reason);
                }
            }
            else if (key != PurchaseStageKey.WarehouseReceipt && Stage(key + 1).Done)
            {
                return PurchaseErrors.StageOrder;
            }
        }

        var skipped = done != stage.Done ? skip : stage.Skipped;
        stage.Apply(done, done ? date ?? stage.Date ?? today : date ?? stage.Date, effectiveStart, note ?? stage.Note, skipped);
        if (done)
        {
            CompleteDeliveryStages();
        }

        Revision++;
        return Result.Success();
    }

    public Result<SupplierContact> AddContact(string rfqNumber, Guid supplierId, DateOnly contactedAt, ContactChannel channel, DateOnly? expectedReplyDate, string note)
    {
        if (_contacts.Count >= MaxEntries)
        {
            return PurchaseErrors.TooManyEntries;
        }

        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var contact = new SupplierContact(Id, rfqNumber, supplierId, contactedAt, channel, expectedReplyDate, note);
        _contacts.Add(contact);
        Revision++;
        return contact;
    }

    public Result<SupplierContact> UpdateContact(Guid contactId, DateOnly contactedAt, ContactChannel channel, DateOnly? expectedReplyDate, string note, bool replied)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var contact = _contacts.SingleOrDefault(c => c.Id == contactId);
        if (contact is null)
        {
            return PurchaseErrors.ContactNotFound;
        }

        contact.Apply(contactedAt, channel, expectedReplyDate, note);
        contact.SetReplied(replied);
        Revision++;
        return contact;
    }

    public Result RemoveContact(Guid contactId)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var contact = _contacts.SingleOrDefault(c => c.Id == contactId);
        if (contact is null)
        {
            return PurchaseErrors.ContactNotFound;
        }

        if (_contacts.Count == 1 && Stage(PurchaseStageKey.RfqSent).Done)
        {
            return PurchaseErrors.StageBlocked("مرحلة طلب العروض منجزة، لا يمكن حذف آخر سجل تواصل.");
        }

        _contacts.Remove(contact);
        Revision++;
        return Result.Success();
    }

    /// <summary>R6: the supplier's contacts in this request are marked replied.</summary>
    public Result<SupplierQuote> AddQuote(Guid supplierId, QuoteData data)
    {
        if (_quotes.Count >= MaxEntries)
        {
            return PurchaseErrors.TooManyEntries;
        }

        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var quote = new SupplierQuote(Id, supplierId, data, Quantity);
        _quotes.Add(quote);
        foreach (var contact in _contacts.Where(c => c.SupplierId == supplierId))
        {
            contact.MarkReplied();
        }

        Revision++;
        return quote;
    }

    /// <summary>T16: an awarded quote keeps its price and offer while its order stands.</summary>
    public Result<SupplierQuote> UpdateQuote(Guid quoteId, QuoteData data)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var quote = _quotes.SingleOrDefault(q => q.Id == quoteId);
        if (quote is null)
        {
            return PurchaseErrors.QuoteNotFound;
        }

        if (_awards.SingleOrDefault(a => a.QuoteId == quoteId) is { } award)
        {
            var newOffer = data.OfferedQuantity ?? quote.OfferedQuantity;
            if (data.UnitPrice != quote.UnitPrice || newOffer != quote.OfferedQuantity)
            {
                if (award.ReceivedOn is not null)
                {
                    return PurchaseErrors.Received;
                }

                if (OrdersLocked)
                {
                    return PurchaseErrors.OrderIssued;
                }
            }

            if (newOffer < award.Quantity)
            {
                return PurchaseErrors.AwardQuantity("الكمية المعروضة لا تقل عن الكمية المرسّاة على هذا العرض.");
            }
        }

        quote.Apply(data);
        Summarize();

        Revision++;
        return quote;
    }

    /// <summary>An awarded quote leaves through <see cref="SetAwards"/> first; a quote's MCDM scores go with it.</summary>
    public Result RemoveQuote(Guid quoteId)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var quote = _quotes.SingleOrDefault(q => q.Id == quoteId);
        if (quote is null)
        {
            return PurchaseErrors.QuoteNotFound;
        }

        if (_quotes.Count == 1 && Stage(PurchaseStageKey.OptionsPresented).Done)
        {
            return PurchaseErrors.StageBlocked("مرحلة تقديم الخيارات منجزة، لا يمكن حذف آخر عرض سعر.");
        }

        if (_awards.Any(a => a.QuoteId == quoteId))
        {
            return PurchaseErrors.StageBlocked("على هذا العرض ترسية، ألغِها أولاً.");
        }

        _quotes.Remove(quote);
        Mcdm = Mcdm with { Scores = Mcdm.Scores.Where(s => s.Key != quoteId).ToDictionary(s => s.Key, s => s.Value) };
        Revision++;
        return Result.Success();
    }

    /// <summary>R8.</summary>
    public Result SetMcdm(McdmMatrix matrix)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        var valid = matrix.Validate(_quotes.Select(q => q.Id).ToHashSet());
        if (valid.IsFailure)
        {
            return valid;
        }

        Mcdm = matrix;
        Revision++;
        return Result.Success();
    }

    /// <summary>T25, R14: for a request without awards. A failed result needs a corrective action; any other result clears it. A null result clears the check.</summary>
    public Result SetQuality(QualityResult? result, string correctiveAction)
    {
        if (Frozen() is { } frozen)
        {
            return frozen;
        }

        if (_awards.Count > 0)
        {
            return PurchaseErrors.UseAward;
        }

        if (result is Procurement.QualityResult.Failed && string.IsNullOrWhiteSpace(correctiveAction))
        {
            return PurchaseErrors.CorrectiveActionRequired;
        }

        if (result is null && Stage(PurchaseStageKey.QualityControl).Done)
        {
            return PurchaseErrors.StageBlocked("مرحلة مراقبة الجودة منجزة، لا يمكن حذف النتيجة.");
        }

        QualityResult = result;
        CorrectiveAction = result is Procurement.QualityResult.Failed ? correctiveAction.Trim() : string.Empty;
        Revision++;
        return Result.Success();
    }

    /// <summary>R11.</summary>
    public Result EnsureDeletable() => IsStarted || HasReceipts ? PurchaseErrors.Started : Result.Success();

    /// <summary>R12: a started request outlives its component or project, unlinked from them.</summary>
    public void Unlink()
    {
        ProjectId = null;
        NodeId = null;
        Revision++;
    }

    /// <summary>Market research days: from its start until it was completed, or until today while still running.</summary>
    public int? ResearchDays(DateOnly today)
    {
        var stage = Stage(PurchaseStageKey.MarketResearch);
        if (stage.StartDate is not { } start)
        {
            return null;
        }

        var end = stage is { Done: true, Date: { } finished } ? finished : today;
        return Math.Max(0, end.DayNumber - start.DayNumber);
    }

    /// <summary>Delay against the planned ETA: until delivery, or until today while still open.</summary>
    public int EtaDelayDays(DateOnly today)
    {
        if ((RevisedEta ?? Eta) is not { } eta)
        {
            return 0;
        }

        var delivered = Stage(PurchaseStageKey.Delivered);
        var reference = delivered is { Done: true, Date: { } date } ? date : today;
        return Math.Max(0, reference.DayNumber - eta.DayNumber);
    }

    public bool IsCompleted => IsReceived;

    /// <summary>The PO is created and the goods have not arrived.</summary>
    public bool IsIncoming => Stage(PurchaseStageKey.PoCreated).Done && !Stage(PurchaseStageKey.Delivered).Done;

    public bool IsAwaitingQuotes => Stage(PurchaseStageKey.RfqSent).Done && !Stage(PurchaseStageKey.OptionsPresented).Done;

    /// <summary>Delivered but not yet received into the warehouse.</summary>
    public bool IsAwaitingReceipt => Stage(PurchaseStageKey.Delivered).Done && !IsReceived;

    /// <summary>The ETA passed and the goods have not arrived.</summary>
    public bool IsDelayedOn(DateOnly today) => (RevisedEta ?? Eta) is { } eta && eta < today && !Stage(PurchaseStageKey.Delivered).Done;

    private Error? Frozen() => IsReceived ? PurchaseErrors.Received : null;

    /// <summary>R4: what is missing before a stage can be completed.</summary>
    private string? Blocker(PurchaseStageKey key, DateOnly? startDate) => key switch
    {
        PurchaseStageKey.MarketResearch when startDate is null => "حدد تاريخ بداية البحث أولاً.",
        PurchaseStageKey.RfqSent when _contacts.Count == 0 => "سجّل مورداً واحداً على الأقل تم التواصل معه.",
        PurchaseStageKey.OptionsPresented when _quotes.Count == 0 => "أدخل عرض سعر واحداً على الأقل.",
        PurchaseStageKey.McdmDecision when _awards.Count == 0 => "رسِّ الطلب على مورد واحد على الأقل.",
        PurchaseStageKey.LeadTime when _awards.Count == 0 && Eta is null => "حدد تاريخ التسليم المقدر.",
        PurchaseStageKey.LeadTime when _awards.Any(a => a.Eta is null && a.ArrivedOn is null && a.ReceivedOn is null) => "حدد تاريخ التسليم المقدر لكل مورد.",
        PurchaseStageKey.Delivered when _awards.Any(a => a.ArrivedOn is null && a.ReceivedOn is null) => "سجّل تاريخ وصول كل ترسية.",
        PurchaseStageKey.QualityControl when _awards.Count == 0 && QualityResult is null => "سجّل نتيجة فحص الجودة.",
        PurchaseStageKey.QualityControl when _awards.Any(a => a.QualityResult is null && a.ReceivedOn is null) => "سجّل نتيجة فحص الجودة لكل ترسية.",
        PurchaseStageKey.WarehouseReceipt when _awards.Count == 0 => "لا ترسية على الطلب ولا يُستلم منه شيء. تخطَّ المرحلة لإغلاقه.",
        PurchaseStageKey.WarehouseReceipt when _awards.Any(a => a.ReceivedOn is null) => "حوّل كل ترسية إلى المستودع، أو تخطَّ المرحلة.",
        _ => null,
    };

    private void Apply(PurchaseData data)
    {
        if (data.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(data), "Quantity must be greater than zero.");
        }

        Title = data.Title.Trim();
        Quantity = data.Quantity;
        Unit = data.Unit;
        Priority = data.Priority;
        WarehouseId = data.WarehouseId;
        Eta = data.Eta;
        RevisedEta = data.RevisedEta;
    }
}
