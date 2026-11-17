using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>A machine or station on the factory floor, belonging to a department, with an hourly rate.</summary>
public sealed class Workstation : AuditableEntity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 150;

    private Workstation() { }

    private Workstation(Guid id) : base(id) { }

    /// <summary>Unique (R13), e.g. WS-LZR-01.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary>Cost of one hour on this station (labour and machine).</summary>
    public decimal HourlyRate { get; private set; }

    public Guid DepartmentId { get; private set; }

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static Workstation Create(string code, string name, decimal hourlyRate, Guid departmentId, Guid? id = null)
    {
        var workstation = id is { } fixedId ? new Workstation(fixedId) : new Workstation();
        workstation.Update(code, name, hourlyRate, departmentId);
        return workstation;
    }

    public void Update(string code, string name, decimal hourlyRate, Guid departmentId)
    {
        if (hourlyRate < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hourlyRate), "Hourly rate cannot be negative.");
        }

        Code = code.Trim();
        Name = name.Trim();
        HourlyRate = hourlyRate;
        DepartmentId = departmentId;
    }
}
