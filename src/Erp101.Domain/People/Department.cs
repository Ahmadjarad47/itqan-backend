using Erp101.Domain.Common;

namespace Erp101.Domain.People;

/// <summary>A department of the factory (laser cutting, welding, procurement…). Employees belong to exactly one.</summary>
public sealed class Department : AuditableEntity
{
    public const int NameMaxLength = 100;
    public const int IconMaxLength = 40;

    private Department() { }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Icon name used by the front end (e.g. <c>zap</c>, <c>flame</c>).</summary>
    public string Icon { get; private set; } = string.Empty;

    public static Department Create(string name, string icon, Guid? id = null)
    {
        var department = id is { } fixedId ? new Department(fixedId) : new Department();
        department.Update(name, icon);
        return department;
    }

    public void Update(string name, string icon)
    {
        Name = name.Trim();
        Icon = icon.Trim();
    }

    private Department(Guid id) : base(id) { }
}
