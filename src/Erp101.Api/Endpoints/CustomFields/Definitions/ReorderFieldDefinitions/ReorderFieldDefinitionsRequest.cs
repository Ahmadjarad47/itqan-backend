using Erp101.Domain.CustomFields;

namespace Erp101.Api.Endpoints.CustomFields.Definitions.ReorderFieldDefinitions;

public sealed record ReorderFieldDefinitionsRequest(CustomFieldEntity Entity, IReadOnlyList<Guid>? Ids);
