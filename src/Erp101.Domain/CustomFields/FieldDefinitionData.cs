namespace Erp101.Domain.CustomFields;

/// <summary>What an administrator edits on a definition (the entity and the type are fixed at creation, F3).</summary>
public sealed record FieldDefinitionData(
    string Label,
    bool Required,
    IReadOnlyList<string> Options,
    string Placeholder,
    string Unit,
    bool Active,
    bool ShowInList);
