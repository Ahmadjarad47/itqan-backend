using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// An operation usually done on a station (spec 21, S1), offered as a checkbox when a route is built from a production line. Its own aggregate,
/// edited row by row in the station operations table; its version is its ETag. A route copies it (S6): changing it later never changes a route.
/// </summary>
public sealed class StationOperation : AuditableEntity
{
    public const int NameMaxLength = 150;
    public const decimal DefaultSetupMinutes = 15;
    public const decimal DefaultRunMinutesPerUnit = 30;

    private StationOperation() { }

    private StationOperation(Guid id) : base(id) { }

    public Guid WorkstationId { get; private set; }

    /// <summary>Its place in the station's list, from 1.</summary>
    public int Order { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public decimal SetupMinutes { get; private set; }

    public decimal RunMinutesPerUnit { get; private set; }

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static StationOperation Create(Guid workstationId, int order, string name, decimal setupMinutes, decimal runMinutesPerUnit, Guid? id = null)
    {
        var operation = id is { } fixedId ? new StationOperation(fixedId) : new StationOperation();
        operation.WorkstationId = workstationId;
        operation.Order = order;
        operation.Update(name, setupMinutes, runMinutesPerUnit);
        return operation;
    }

    public void Update(string name, decimal setupMinutes, decimal runMinutesPerUnit)
    {
        if (setupMinutes < 0 || runMinutesPerUnit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(setupMinutes), "Minutes cannot be negative.");
        }

        Name = name.Trim();
        SetupMinutes = setupMinutes;
        RunMinutesPerUnit = runMinutesPerUnit;
    }

    /// <summary>To another place in a station's list (the same station or another one).</summary>
    public void MoveTo(Guid workstationId, int order)
    {
        WorkstationId = workstationId;
        Order = order;
    }
}
