using System.Text.Json;
using Erp101.Domain.CustomFields;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Erp101.Infrastructure.Persistence.Configurations.CustomFields;

/// <summary>The jsonb <c>custom_fields</c> column every customizable record carries (spec 08, §2).</summary>
internal static class CustomFieldsColumn
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Maps <see cref="ICustomizable.CustomFields"/> to <c>custom_fields jsonb NOT NULL DEFAULT '{}'</c>.</summary>
    public static void HasCustomFields<T>(this EntityTypeBuilder<T> builder)
        where T : class, ICustomizable
    {
        builder.Property<IReadOnlyDictionary<string, JsonElement>>(nameof(ICustomizable.CustomFields))
            .HasColumnName("custom_fields")
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'{}'::jsonb")
            .HasConversion(
                values => JsonSerializer.Serialize(values, Json),
                text => (IReadOnlyDictionary<string, JsonElement>)JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(text, Json)!,
                new ValueComparer<IReadOnlyDictionary<string, JsonElement>>(
                    (a, b) => JsonSerializer.Serialize(a, Json) == JsonSerializer.Serialize(b, Json),
                    values => JsonSerializer.Serialize(values, Json).GetHashCode(StringComparison.Ordinal),
                    values => (IReadOnlyDictionary<string, JsonElement>)JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(values, Json), Json)!));
    }
}
