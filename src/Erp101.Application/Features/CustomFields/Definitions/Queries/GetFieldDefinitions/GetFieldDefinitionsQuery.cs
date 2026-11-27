using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Definitions.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Definitions.Queries.GetFieldDefinitions;

/// <summary>By entity then position. <paramref name="ActiveOnly"/> keeps the fields forms show.</summary>
public sealed record GetFieldDefinitionsQuery(CustomFieldEntity? Entity, bool ActiveOnly) : IQuery<IReadOnlyList<FieldDefinitionResponse>>;
