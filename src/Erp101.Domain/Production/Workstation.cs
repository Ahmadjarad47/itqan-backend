using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// A machine or station on the factory floor, belonging to a department and (optionally) to a production line. Its hourly cost is a
/// history of prices (<see cref="WorkstationRate"/>): the price in force on a date is the latest row dated on or before it (spec 12, L2).
/// Aggregate root of its rates: they change only through here and bump <see cref="RatesRevision"/>, so the station's version (ETag) covers them.
/// </summary>
public sealed class Workstation : AuditableEntity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 150;

    /// <summary>The first price of every station applies from here, so it covers every date.</summary>
    public static readonly DateOnly BaselineDate = new(2000, 1, 1);

    private readonly List<WorkstationRate> _rates = [];

    private Workstation() { }

    private Workstation(Guid id) : base(id) { }

    /// <summary>Unique (R13), e.g. WS-LZR-01.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary>Optional (2026-12-12, owner): null for a station under no department.</summary>
    public Guid? DepartmentId { get; private set; }

    /// <summary>Null for a station that is not under any line (L1).</summary>
    public Guid? LineId { get; private set; }

    /// <summary>Incremented by every rate change, so the station row (and its ETag) changes with its rates.</summary>
    public int RatesRevision { get; private set; }

    public IReadOnlyCollection<WorkstationRate> Rates => _rates.AsReadOnly();

    /// <summary>L2: a new station comes with its first price. <paramref name="id"/> is only given by the seed.</summary>
    public static Workstation Create(string code, string name, decimal hourlyRate, Guid? departmentId, Guid? lineId = null, Guid? id = null)
    {
        var workstation = id is { } fixedId ? new Workstation(fixedId) : new Workstation();
        workstation.Update(code, name, departmentId, lineId);
        workstation._rates.Add(new WorkstationRate(workstation.Id, hourlyRate, BaselineDate));
        return workstation;
    }

    public void Update(string code, string name, Guid? departmentId, Guid? lineId)
    {
        Code = code.Trim();
        Name = name.Trim();
        DepartmentId = departmentId;
        LineId = lineId;
    }

    /// <summary>L2: the price in force on <paramref name="date"/>.</summary>
    public decimal RateOn(DateOnly date) => Rates.Where(r => r.EffectiveFrom <= date).MaxBy(r => r.EffectiveFrom)?.Rate ?? 0;

    /// <summary>L3: a new price from a date; a date that already has one is refused.</summary>
    public Result AddRate(decimal rate, DateOnly effectiveFrom)
    {
        if (rate < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rate), "Hourly rate cannot be negative.");
        }

        if (_rates.Exists(r => r.EffectiveFrom == effectiveFrom))
        {
            return WorkstationErrors.RateDateTaken;
        }

        _rates.Add(new WorkstationRate(Id, rate, effectiveFrom));
        RatesRevision++;
        return Result.Success();
    }

    /// <summary>L3: only a price that has not come into force yet can be removed.</summary>
    public Result RemoveRate(Guid rateId, DateOnly today)
    {
        var rate = _rates.Find(r => r.Id == rateId);
        if (rate is null)
        {
            return WorkstationErrors.RateNotFound;
        }

        if (rate.EffectiveFrom <= today)
        {
            return WorkstationErrors.RateLocked;
        }

        _rates.Remove(rate);
        RatesRevision++;
        return Result.Success();
    }
}
