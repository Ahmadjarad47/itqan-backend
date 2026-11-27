using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.CreateFieldDefinition;

/// <summary>F1, F2: goes last in its entity. The entity and the type never change afterwards (F3).</summary>
public sealed record CreateFieldDefinitionCommand(
    CustomFieldEntity Entity,
    CustomFieldType Type,
    string Label,
    bool Required,
    IReadOnlyList<string> Options,
    string Placeholder,
    string Unit,
    bool Active,
    bool ShowInList) : ICommand<FieldDefinitionResponse>;
