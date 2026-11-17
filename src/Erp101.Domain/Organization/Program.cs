using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Groups related projects under the company (e.g. "A — production and conveying lines").</summary>
public sealed class Program : AuditableEntity
{
    public const int CodeMaxLength = 20;
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 500;

    private Program() { }

    private Program(Guid id) : base(id) { }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    /// <summary><paramref name="id"/> is only given by the seed, to keep it idempotent.</summary>
    public static Program Create(string code, string name, string description, Guid? id = null)
    {
        var program = id is { } fixedId ? new Program(fixedId) : new Program();
        program.Update(code, name, description);
        return program;
    }

    public void Update(string code, string name, string description)
    {
        Code = code.Trim();
        Name = name.Trim();
        Description = description.Trim();
    }
}
