using System.Globalization;

namespace Erp101.Domain.Procurement;

/// <summary>R1: PR-&lt;year&gt;-&lt;NNN&gt;, one after the year's highest.</summary>
public static class PurchaseNumbers
{
    public static string Prefix(int year) => $"PR-{year}-";

    public static string Next(int year, IEnumerable<string> existing)
    {
        var prefix = Prefix(year);
        var highest = 0;
        foreach (var number in existing)
        {
            if (number.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(number.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
                && n > highest)
            {
                highest = n;
            }
        }

        return string.Create(CultureInfo.InvariantCulture, $"{prefix}{highest + 1:D3}");
    }
}
