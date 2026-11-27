using System.Text.Json;

namespace Erp101.Application.Features.CustomFields.Values.Common;

/// <summary>
/// A record's custom values and the labels of the active required fields still without a value. <paramref name="Version"/> is the record's
/// version (its ETag), which the values are part of.
/// </summary>
public sealed record CustomValuesResponse(IReadOnlyDictionary<string, JsonElement> Values, IReadOnlyList<string> Missing, uint Version);
