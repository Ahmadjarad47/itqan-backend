using Erp101.Domain.Common;

namespace Erp101.Domain.Organization;

/// <summary>Spec 19, T3: how the component codes of a template become the codes of its production copy.</summary>
public static class ProductionCopyCodes
{
    /// <summary>The part of a code before its first <c>-</c> (the whole code when it has none): RADP-A102 gives RADP.</summary>
    public static string PrefixOf(string code)
    {
        var trimmed = code.Trim();
        var dash = trimmed.IndexOf('-', StringComparison.Ordinal);
        return dash < 0 ? trimmed : trimmed[..dash];
    }

    /// <summary>
    /// <c>&lt;old prefix&gt;-&lt;rest&gt;</c> becomes <c>&lt;new prefix&gt;-&lt;rest&gt;</c>; a code that does not start with the old prefix becomes
    /// <c>&lt;new prefix&gt;-&lt;code&gt;</c>. The root is not remapped here: it takes the project's code (B1).
    /// </summary>
    public static string Remap(string code, string oldPrefix, string newPrefix) =>
        code.StartsWith(oldPrefix + "-", StringComparison.Ordinal)
            ? newPrefix + code[oldPrefix.Length..]
            : $"{newPrefix}-{code}";

    /// <summary>T3: the copy's prefix must differ from the template's.</summary>
    public static Result CheckPrefixes(string templateCode, string copyCode) =>
        string.Equals(PrefixOf(templateCode), PrefixOf(copyCode), StringComparison.OrdinalIgnoreCase)
            ? ProjectErrors.InvalidCode("بادئة رمز النسخة (الجزء قبل أول -) لازم تختلف عن بادئة القالب.")
            : Result.Success();
}
