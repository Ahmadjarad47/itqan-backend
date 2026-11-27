using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.UpdateFieldDefinition;

/// <summary>F1, F3: everything but the entity and the type. Deactivating hides the field from forms; its stored values are kept.</summary>
public sealed record UpdateFieldDefinitionCommand(
    Guid Id,
    string Label,
    bool Required,
    IReadOnlyList<string> Options,
    string Placeholder,
    string Unit,
    bool Active,
    bool ShowInList,
    uint ExpectedVersion) : ICommand<FieldDefinitionResponse>;
