using Erp101.Domain.Common;

namespace Erp101.Domain.CustomFields;

/// <summary>
/// A field an administrator defined for one kind of record. Its <c>Id</c> is the key of the values stored in records, which is why
/// its entity and type never change (F3). Rule numbers refer to docs/modules/08-custom-fields.md §4.
/// </summary>
public sealed class FieldDefinition : AuditableEntity
{
    public const int LabelMaxLength = 100;
    public const int OptionMaxLength = 100;
    public const int MaxOptions = 50;
    public const int PlaceholderMaxLength = 100;
    public const int UnitMaxLength = 30;

    private string[] _options = [];

    private FieldDefinition() { }

    private FieldDefinition(Guid id) : base(id) { }

    public CustomFieldEntity Entity { get; private set; }

    public string Label { get; private set; } = string.Empty;

    public CustomFieldType Type { get; private set; }

    public bool Required { get; private set; }

    /// <summary>The choices of a select or multiselect field; empty for every other type.</summary>
    public IReadOnlyList<string> Options => _options;

    public string Placeholder { get; private set; } = string.Empty;

    public string Unit { get; private set; } = string.Empty;

    /// <summary>1-based, unique and gap-free within its entity as far as the handlers keep it (F2).</summary>
    public int Position { get; private set; }

    public bool Active { get; private set; }

    /// <summary>Also shown as a column in the entity's list (suppliers and cards).</summary>
    public bool ShowInList { get; private set; }

    public bool HasChoices => Type is CustomFieldType.Select or CustomFieldType.Multiselect;

    /// <summary>F1. <paramref name="id"/> is only given by the seed.</summary>
    public static Result<FieldDefinition> Create(CustomFieldEntity entity, CustomFieldType type, FieldDefinitionData data, int position, Guid? id = null)
    {
        var definition = id is { } fixedId ? new FieldDefinition(fixedId) : new FieldDefinition();
        definition.Entity = entity;
        definition.Type = type;
        definition.Position = position;
        var applied = definition.Apply(data);
        return applied.IsFailure ? applied.Error : definition;
    }

    /// <summary>F1, F3: everything but the entity and the type.</summary>
    public Result Update(FieldDefinitionData data) => Apply(data);

    public void MoveTo(int position) => Position = position;

    private Result Apply(FieldDefinitionData data)
    {
        var label = data.Label.Trim();
        if (label.Length is 0 or > LabelMaxLength)
        {
            return CustomFieldErrors.InvalidLabel;
        }

        var options = data.Options.Select(o => o.Trim()).ToArray();
        var validOptions = HasChoices
            ? options.Length is >= 1 and <= MaxOptions && options.All(o => o.Length is >= 1 and <= OptionMaxLength) && options.Distinct().Count() == options.Length
            : options.Length == 0;
        if (!validOptions)
        {
            return CustomFieldErrors.InvalidOptions;
        }

        Label = label;
        Required = data.Required;
        _options = options;
        Placeholder = data.Placeholder.Trim();
        Unit = data.Unit.Trim();
        Active = data.Active;
        ShowInList = data.ShowInList;
        return Result.Success();
    }
}
