using System.Globalization;
using System.Text.Json;
using Erp101.Domain.Common;

namespace Erp101.Domain.CustomFields;

/// <summary>
/// Checks and merges the custom values of a record against the entity's definitions (F5 to F7). Values are keyed by the definition id.
/// </summary>
public static class CustomFieldValues
{
    public const int TextMaxLength = 500;
    public const int TextareaMaxLength = 4000;
    public const int UrlMaxLength = 500;

    public static IReadOnlyDictionary<string, JsonElement> None { get; } = new Dictionary<string, JsonElement>();

    /// <summary>
    /// The record's values after saving <paramref name="incoming"/> (F5 to F7). Keys must be <b>active</b> definitions; each value is checked by
    /// type; a null, empty text or empty list clears it; a field left out is cleared too. Values of definitions that are deleted or
    /// deactivated are kept as they are. Every active required field must end up with a value (F6).
    /// </summary>
    public static Result<IReadOnlyDictionary<string, JsonElement>> Save(
        IReadOnlyCollection<FieldDefinition> definitions,
        IReadOnlyDictionary<string, JsonElement> existing,
        IReadOnlyDictionary<string, JsonElement> incoming)
    {
        var active = definitions.Where(d => d.Active).ToDictionary(d => Key(d));
        if (incoming.Keys.FirstOrDefault(k => !active.ContainsKey(k)) is { } unknown)
        {
            return CustomFieldErrors.UnknownField(unknown);
        }

        var result = existing.Where(e => !active.ContainsKey(e.Key)).ToDictionary(e => e.Key, e => e.Value);
        foreach (var definition in active.Values)
        {
            if (!incoming.TryGetValue(Key(definition), out var value) || IsEmpty(value))
            {
                continue;
            }

            var checkedValue = Check(definition, value);
            if (checkedValue.IsFailure)
            {
                return checkedValue.Error;
            }

            result[Key(definition)] = checkedValue.Value;
        }

        var missing = MissingLabels(active.Values, result);
        return missing.Count > 0 ? CustomFieldErrors.Required(missing) : Result.Success<IReadOnlyDictionary<string, JsonElement>>(result);
    }

    /// <summary>The labels of the active required fields that have no value in <paramref name="values"/> (for screens to flag, F6).</summary>
    public static IReadOnlyList<string> Missing(IEnumerable<FieldDefinition> definitions, IReadOnlyDictionary<string, JsonElement> values) =>
        MissingLabels(definitions.Where(d => d.Active), values);

    public static string Key(FieldDefinition definition) => definition.Id.ToString();

    private static List<string> MissingLabels(IEnumerable<FieldDefinition> active, IReadOnlyDictionary<string, JsonElement> values) =>
        [.. active.Where(d => d.Required && (!values.TryGetValue(Key(d), out var v) || IsEmpty(v))).OrderBy(d => d.Position).Select(d => d.Label)];

    /// <summary>Null, an empty (or blank) text, or an empty list: no value.</summary>
    private static bool IsEmpty(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => true,
        JsonValueKind.String => string.IsNullOrWhiteSpace(value.GetString()),
        JsonValueKind.Array => value.GetArrayLength() == 0,
        _ => false,
    };

    private static Result<JsonElement> Check(FieldDefinition d, JsonElement value)
    {
        Error Invalid(string reason) => CustomFieldErrors.InvalidValue(d.Label, reason);

        switch (d.Type)
        {
            case CustomFieldType.Text:
                return OfText(value, TextMaxLength) is { } text ? Clone(JsonSerializer.SerializeToElement(text.Trim())) : Invalid($"نص حتى {TextMaxLength} حرف");

            case CustomFieldType.Textarea:
                return OfText(value, TextareaMaxLength) is { } area ? Clone(JsonSerializer.SerializeToElement(area.Trim())) : Invalid($"نص حتى {TextareaMaxLength} حرف");

            case CustomFieldType.Number:
                return value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out _) ? Clone(value) : Invalid("رقم");

            case CustomFieldType.Date:
                return value.ValueKind == JsonValueKind.String
                    && DateOnly.TryParseExact(value.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? Clone(JsonSerializer.SerializeToElement(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
                    : Invalid("تاريخ بصيغة yyyy-MM-dd");

            case CustomFieldType.Select:
                return value.ValueKind == JsonValueKind.String && d.Options.Contains(value.GetString()!.Trim())
                    ? Clone(JsonSerializer.SerializeToElement(value.GetString()!.Trim()))
                    : Invalid("اختر أحد الخيارات المعرَّفة");

            case CustomFieldType.Multiselect:
            {
                if (value.ValueKind != JsonValueKind.Array || value.EnumerateArray().Any(e => e.ValueKind != JsonValueKind.String))
                {
                    return Invalid("قائمة من الخيارات المعرَّفة");
                }

                var chosen = value.EnumerateArray().Select(e => e.GetString()!.Trim()).ToList();
                return chosen.All(d.Options.Contains) && chosen.Distinct().Count() == chosen.Count
                    ? Clone(JsonSerializer.SerializeToElement(chosen))
                    : Invalid("خيارات معرَّفة وغير مكررة");
            }

            case CustomFieldType.Checkbox:
                return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? Clone(value) : Invalid("نعم أو لا");

            case CustomFieldType.Url:
                return OfText(value, UrlMaxLength) is { } url
                    && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
                    && uri.Scheme is "http" or "https"
                    ? Clone(JsonSerializer.SerializeToElement(url.Trim()))
                    : Invalid("رابط كامل يبدأ بـ http أو https");

            default:
                return Invalid("نوع غير معروف");
        }
    }

    private static string? OfText(JsonElement value, int maxLength) =>
        value.ValueKind == JsonValueKind.String && value.GetString() is { } text && text.Trim().Length <= maxLength ? text : null;

    /// <summary>A copy that does not depend on the request's parsed document.</summary>
    private static JsonElement Clone(JsonElement value) => value.Clone();
}
