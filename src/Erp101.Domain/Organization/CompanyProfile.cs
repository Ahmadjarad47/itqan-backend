using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>
/// The company at the root of the hierarchy (company → program → project → model → serial unit).
/// Exactly one row; the front end kept it as a local preference (<c>erp101.company</c>).
/// </summary>
public sealed class CompanyProfile : AuditableEntity
{
    public const int CodeMaxLength = 20;
    public const int NameMaxLength = 150;

    /// <summary>Fixed id of the single row.</summary>
    public static readonly Guid SingletonId = new("01970000-0000-7000-8003-000000000001");

    private CompanyProfile() { }

    private CompanyProfile(Guid id) : base(id) { }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public static CompanyProfile Create(string code, string name)
    {
        var company = new CompanyProfile(SingletonId);
        company.Update(code, name);
        return company;
    }

    public void Update(string code, string name)
    {
        Code = code.Trim();
        Name = name.Trim();
    }
}
