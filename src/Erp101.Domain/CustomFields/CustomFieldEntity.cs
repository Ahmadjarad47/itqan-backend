namespace Erp101.Domain.CustomFields;

/// <summary>The kinds of records that carry custom fields. Sent as kebab-case text: bom-node, supplier, purchase, material, operation.</summary>
public enum CustomFieldEntity
{
    BomNode = 0,
    Supplier = 1,
    Purchase = 2,
    Material = 3,
    Operation = 4,
}
