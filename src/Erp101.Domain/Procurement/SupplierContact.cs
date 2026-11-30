using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>A supplier that was asked for a price quotation (RFQ). Part of its <see cref="PurchaseRequest"/>.</summary>
public sealed class SupplierContact : Entity
{
    public const int NoteMaxLength = 500;

    private SupplierContact() { }

    internal SupplierContact(Guid requestId, string rfqNumber, Guid supplierId, DateOnly contactedAt, ContactChannel channel, DateOnly? expectedReplyDate, string note)
    {
        RequestId = requestId;
        RfqNumber = rfqNumber;
        SupplierId = supplierId;
        Apply(contactedAt, channel, expectedReplyDate, note);
    }

    public Guid RequestId { get; private set; }

    public Guid SupplierId { get; private set; }

    /// <summary>T5: RFQ-YYYY-NNN, given by the server and never changed.</summary>
    public string RfqNumber { get; private set; } = string.Empty;

    public DateOnly ContactedAt { get; private set; }

    public ContactChannel Channel { get; private set; }

    public DateOnly? ExpectedReplyDate { get; private set; }

    public string Note { get; private set; } = string.Empty;

    public bool Replied { get; private set; }

    /// <summary>The reply date passed without a quotation.</summary>
    public bool IsOverdueOn(DateOnly today) => !Replied && ExpectedReplyDate is { } due && due < today;

    internal void Apply(DateOnly contactedAt, ContactChannel channel, DateOnly? expectedReplyDate, string note)
    {
        ContactedAt = contactedAt;
        Channel = channel;
        ExpectedReplyDate = expectedReplyDate;
        Note = note.Trim();
    }

    internal void MarkReplied() => Replied = true;

    internal void SetReplied(bool replied) => Replied = replied;
}
