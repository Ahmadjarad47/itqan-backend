using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Definitions.Common;

/// <summary>A field definition. <paramref name="Id"/> is the key of the values stored in records. <paramref name="Version"/> is the ETag.</summary>
public sealed record FieldDefinitionResponse(
    Guid Id,
    CustomFieldEntity Entity,
    string Label,
    CustomFieldType Type,
    bool Required,
    IReadOnlyList<string> Options,
    string Placeholder,
    string Unit,
    int Position,
    bool Active,
    bool ShowInList,
    DateTimeOffset CreatedAt,
    uint Version);
