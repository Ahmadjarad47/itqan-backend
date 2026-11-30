using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>One of the 10 stages of a purchase request. Created with the request; changed through it.</summary>
public sealed class PurchaseStage : Entity
{
    public const int NoteMaxLength = 1000;

    private PurchaseStage() { }

    internal PurchaseStage(Guid requestId, PurchaseStageKey key)
    {
        RequestId = requestId;
        Key = key;
        Position = (int)key + 1;
    }

    public Guid RequestId { get; private set; }

    public PurchaseStageKey Key { get; private set; }

    /// <summary>1 to 10.</summary>
    public int Position { get; private set; }

    public bool Done { get; private set; }

    /// <summary>Completion date (for market research: the end of the search).</summary>
    public DateOnly? Date { get; private set; }

    /// <summary>When work started; measures the market-research duration.</summary>
    public DateOnly? StartDate { get; private set; }

    public string Note { get; private set; } = string.Empty;

    /// <summary>T7: completed without its preconditions.</summary>
    public bool Skipped { get; private set; }

    internal void Apply(bool done, DateOnly? date, DateOnly? startDate, string note, bool skipped)
    {
        Skipped = done && skipped;
        Done = done;
        Date = date;
        StartDate = startDate;
        Note = note.Trim();
    }
}
