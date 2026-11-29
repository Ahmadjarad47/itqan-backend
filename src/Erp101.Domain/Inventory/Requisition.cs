using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>
/// A material requisition (طلب احتياج) served by the warehouse. Aggregate root of its lines: line changes bump
/// <see cref="LinesRevision"/>, so the version (ETag) covers them.
/// </summary>
public sealed class Requisition : AuditableEntity
{
    public const int NumberMaxLength = 40;
    public const int MaxLines = 200;
    public const int RequesterMaxLength = 150;
    public const int NotesMaxLength = 1000;

    private readonly List<RequisitionLine> _lines = [];

    private Requisition() { }

    private Requisition(Guid id) : base(id) { }

    /// <summary>Q1: MR-2026-007 for system requisitions, the paper form's number otherwise.</summary>
    public string Number { get; private set; } = string.Empty;

    public RequisitionOrigin Origin { get; private set; }

    public Guid? DepartmentId { get; private set; }

    /// <summary>Free-text requesting party (used for paper requisitions).</summary>
    public string Requester { get; private set; } = string.Empty;

    public Guid? ProjectId { get; private set; }

    public DateOnly RequestDate { get; private set; }

    public DateOnly DueDate { get; private set; }

    /// <summary>The warehouse asked to serve it (a preference when issuing).</summary>
    public Guid? WarehouseId { get; private set; }

    public RequisitionStatus Status { get; private set; }

    public string Notes { get; private set; } = string.Empty;

    public DateOnly? DeliveredAt { get; private set; }

    public int LinesRevision { get; private set; }

    public IReadOnlyCollection<RequisitionLine> Lines => _lines.AsReadOnly();

    public bool IsOpen => Status is not (RequisitionStatus.Delivered or RequisitionStatus.Cancelled);

    /// <summary>Q8.</summary>
    public bool IsOverdueOn(DateOnly today) => IsOpen && DueDate < today;

    /// <summary>New requisitions start as <see cref="RequisitionStatus.New"/>. <paramref name="id"/> is only given by the seed.</summary>
    public static Requisition Create(RequisitionOrigin origin, string number, RequisitionData data, Guid? id = null)
    {
        var requisition = id is { } fixedId ? new Requisition(fixedId) : new Requisition();
        requisition.Origin = origin;
        requisition.Number = number.Trim();
        requisition.Apply(data);
        return requisition;
    }

    /// <summary>Q5: only while new or preparing.</summary>
    public Result Update(RequisitionData data)
    {
        if (Status is not (RequisitionStatus.New or RequisitionStatus.Preparing))
        {
            return IsOpen ? RequisitionErrors.NotEditable : RequisitionErrors.Closed;
        }

        Apply(data);
        return Result.Success();
    }

    /// <summary>Q3, Q4: one step along new ↔ preparing ↔ ready, or cancelled from any open state. Delivered only by <see cref="MarkDelivered"/>.</summary>
    public Result ChangeStatus(RequisitionStatus status)
    {
        if (!IsOpen)
        {
            return RequisitionErrors.Closed;
        }

        var allowed = status == RequisitionStatus.Cancelled
            || (status is RequisitionStatus.New or RequisitionStatus.Preparing or RequisitionStatus.Ready && Math.Abs((int)status - (int)Status) == 1);
        if (!allowed)
        {
            return RequisitionErrors.InvalidStatus;
        }

        Status = status;
        return Result.Success();
    }

    /// <summary>Q6: after its lines were issued.</summary>
    public Result MarkDelivered(DateOnly date)
    {
        if (!IsOpen)
        {
            return RequisitionErrors.Closed;
        }

        Status = RequisitionStatus.Delivered;
        DeliveredAt = date;
        return Result.Success();
    }

    private void Apply(RequisitionData data)
    {
        if (data.DepartmentId is null && string.IsNullOrWhiteSpace(data.Requester))
        {
            throw new ArgumentException("A department or a requester is required (Q2).", nameof(data));
        }

        if (data.DueDate < data.RequestDate || data.Lines.Count == 0)
        {
            throw new ArgumentException("The due date must not precede the request date and there must be lines (Q2).", nameof(data));
        }

        DepartmentId = data.DepartmentId;
        Requester = data.Requester.Trim();
        ProjectId = data.ProjectId;
        RequestDate = data.RequestDate;
        DueDate = data.DueDate;
        WarehouseId = data.WarehouseId;
        Notes = data.Notes.Trim();

        var lines = data.Lines.Select(l => new RequisitionLine(Id, l.MaterialId, l.Quantity, l.Note)).ToList();
        _lines.Clear();
        _lines.AddRange(lines);
        LinesRevision++;
    }
}
