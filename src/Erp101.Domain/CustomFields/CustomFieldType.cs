namespace Erp101.Domain.CustomFields;

/// <summary>How a field's value is entered and checked. A definition's type never changes (F3).</summary>
public enum CustomFieldType
{
    Text = 0,
    Textarea = 1,
    Number = 2,
    Date = 3,
    Select = 4,
    Multiselect = 5,
    Checkbox = 6,
    Url = 7,
}
