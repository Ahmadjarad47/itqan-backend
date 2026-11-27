using Erp101.Domain.CustomFields;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.CreateFieldDefinition;

public sealed record CreateFieldDefinitionRequest(
    CustomFieldEntity Entity,
    CustomFieldType Type,
    string? Label,
    bool Required,
    IReadOnlyList<string>? Options,
    string? Placeholder,
    string? Unit,
    bool Active = true,
    bool ShowInList = false);
