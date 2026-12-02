using Erp101.Domain.Common;

namespace Erp101.Domain.Production;

/// <summary>
/// A production line (خط إنتاج): a group of workstations on the factory floor. Lines are added by the user, so the company can
/// set them up as its machines arrive (spec 12, L1).
/// </summary>
public sealed class Line : AuditableEntity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 150;

    private Line() { }

    private Line(Guid id) : base(id) { }

    /// <summary>Unique, e.g. LINE-HEAVY.</summary>
    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary><paramref name="id"/> is only given by the seed.</summary>
    public static Line Create(string code, string name, Guid? id = null)
    {
        var line = id is { } fixedId ? new Line(fixedId) : new Line();
        line.Update(code, name);
        return line;
    }

    public void Update(string code, string name)
    {
        Code = code.Trim();
        Name = name.Trim();
    }
}
