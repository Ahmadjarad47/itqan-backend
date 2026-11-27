namespace Erp101.Api.Endpoints.CustomFields.Definitions.UpdateFieldDefinition;

public sealed record UpdateFieldDefinitionRequest(
    string? Label,
    bool Required,
    IReadOnlyList<string>? Options,
    string? Placeholder,
    string? Unit,
    bool Active = true,
    bool ShowInList = false);
