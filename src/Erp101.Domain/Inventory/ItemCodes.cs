namespace Erp101.Domain.Inventory;

public static class ItemCodes
{
    /// <summary>
    /// M1: <c>&lt;category&gt;-&lt;nature&gt;-0001</c> with the first free number (ITM when neither is chosen),
    /// e.g. RAW-MEC-0007.
    /// </summary>
    public static string Suggest(IEnumerable<string?> prefixParts, IReadOnlySet<string> takenCodes)
    {
        var parts = prefixParts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim().ToUpperInvariant()).ToList();
        var prefix = parts.Count == 0 ? "ITM" : string.Join('-', parts);
        var n = 1;
        while (takenCodes.Contains($"{prefix}-{n:0000}"))
        {
            n++;
        }

        return $"{prefix}-{n:0000}";
    }
}
