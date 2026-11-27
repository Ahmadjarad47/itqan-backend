using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Values.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Values.Queries.GetCustomValues;

/// <summary>A record's custom values and the active required fields it still lacks (the record's view permission).</summary>
public sealed record GetCustomValuesQuery(CustomFieldEntity Entity, Guid Id) : IQuery<CustomValuesResponse>;
