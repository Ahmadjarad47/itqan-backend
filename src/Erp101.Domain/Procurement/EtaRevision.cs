using Erp101.Domain.Common;

namespace Erp101.Domain.Procurement;

/// <summary>T17: one change of a revised ETA, with its reason. <see cref="AwardId"/> is null for a request without awards (T25).</summary>
public sealed class EtaRevision : AuditableEntity
{
    public const int ReasonMaxLength = 500;

    private EtaRevision() { }

    internal EtaRevision(Guid requestId, Guid? awardId, DateOnly? previousDate, DateOnly? newDate, string reason)
    {
        RequestId = requestId;
        AwardId = awardId;
        PreviousDate = previousDate;
        NewDate = newDate;
        Reason = reason.Trim();
    }

    public Guid RequestId { get; private set; }

    public Guid? AwardId { get; private set; }

    public DateOnly? PreviousDate { get; private set; }

    public DateOnly? NewDate { get; private set; }

    public string Reason { get; private set; } = string.Empty;
}
