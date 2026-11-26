using System.Text.Json;

namespace Erp101.Domain.CustomFields;

/// <summary>
/// A record that carries custom field values (<c>{ "&lt;definition id&gt;": value }</c>), stored with it in one jsonb column, so the
/// record's version (ETag) covers them. Implemented by components, suppliers, purchase requests, product cards and operations.
/// </summary>
public interface ICustomizable
{
    uint Version { get; }

    bool HasVersion(uint expected);

    IReadOnlyDictionary<string, JsonElement> CustomFields { get; }

    /// <summary>Replaces the values (already checked by <see cref="CustomFieldValues"/>).</summary>
    void SetCustomFields(IReadOnlyDictionary<string, JsonElement> values);
}
