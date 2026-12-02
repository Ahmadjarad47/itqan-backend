using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// The hourly cost of a machine from a date on (spec 12, L2, L3). Part of its <see cref="Workstation"/>. A new price is a new row, so
/// what an operation recorded at an older price is never rewritten.
/// </summary>
public sealed class WorkstationRate : AuditableEntity
{
    private WorkstationRate() { }

    internal WorkstationRate(Guid workstationId, decimal rate, DateOnly effectiveFrom)
    {
        if (rate < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rate), "Hourly rate cannot be negative.");
        }

        WorkstationId = workstationId;
        Rate = rate;
        EffectiveFrom = effectiveFrom;
    }

    public Guid WorkstationId { get; private set; }

    public decimal Rate { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }
}
