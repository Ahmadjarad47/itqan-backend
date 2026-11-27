using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;

namespace Erp101.Application.Features.CustomFields.Definitions.Queries.GetFieldDefinitionById;

public sealed record GetFieldDefinitionByIdQuery(Guid Id) : IQuery<FieldDefinitionResponse>;
