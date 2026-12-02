namespace Erp101.Infrastructure.Persistence.Converters;

/// <summary>The same kebab-case text as <see cref="KebabCaseEnumConverter{TEnum}"/>, for values that sit inside a text array.</summary>
internal static class KebabCase
{
    public static string Of<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        System.Text.Json.JsonNamingPolicy.KebabCaseLower.ConvertName(value.ToString());

    public static TEnum Parse<TEnum>(string text)
        where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Single(v => Of(v) == text);
}
