using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Definitions.Commands.ReorderFieldDefinitions;

/// <summary>F2: the entity's definitions in their new order; the list must hold every one of them exactly once.</summary>
public sealed record ReorderFieldDefinitionsCommand(CustomFieldEntity Entity, IReadOnlyList<Guid> Ids) : ICommand<IReadOnlyList<FieldDefinitionResponse>>;
