using Erp101.Domain.Common;

namespace Erp101.Domain.Inventory;

/// <summary>An entry of the product card's dropdown lists. Its short code builds item codes (RAW-MEC-0007).</summary>
public sealed class CatalogOption : AuditableEntity
{
    public const int NameMaxLength = 100;
    public const int CodeMaxLength = 10;

    private CatalogOption() { }

    private CatalogOption(Guid id) : base(id) { }

    public CatalogList List { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Unique within its list.</summary>
    public string Code { get; private set; } = string.Empty;

    public static CatalogOption Create(CatalogList list, string name, string code, Guid? id = null)
    {
        var option = id is { } fixedId ? new CatalogOption(fixedId) : new CatalogOption();
        option.List = list;
        option.Update(name, code);
        return option;
    }

    public void Update(string name, string code)
    {
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
    }
}
