using System.Text.Json;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.CustomFields.Values.Common;
using Erp101.Domain.CustomFields;

namespace Erp101.Application.Features.CustomFields.Values.Commands.SetCustomValues;

/// <summary>
/// F5 to F8: saves the values of a record of the given kind (the record's own edit permission, its ETag). Keys are active definitions' ids;
/// a field left out is cleared. Returns the new values and the record's new version.
/// </summary>
public sealed record SetCustomValuesCommand(CustomFieldEntity Entity, Guid Id, IReadOnlyDictionary<string, JsonElement> Values, uint ExpectedVersion)
    : ICommand<CustomValuesResponse>;
