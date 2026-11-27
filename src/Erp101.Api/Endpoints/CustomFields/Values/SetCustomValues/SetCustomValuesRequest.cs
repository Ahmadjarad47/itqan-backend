using System.Text.Json;

namespace Erp101.Api.Endpoints.CustomFields.Values.SetCustomValues;

public sealed record SetCustomValuesRequest(Dictionary<string, JsonElement>? Values);
