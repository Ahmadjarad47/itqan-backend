using System.Text;
using System.Text.RegularExpressions;

namespace Erp101.Domain.Inventory;

/// <summary>M2: duplicate detection between item descriptions, as the front end's <c>normalizeText</c> / <c>textSimilarity</c>.</summary>
public static partial class TextMatching
{
    /// <summary>Lower case, no diacritics or tatweel, unified alef/teh marbuta/yeh, words only.</summary>
    public static string Normalize(string value)
    {
        var text = DiacriticsOrTatweel().Replace(value.ToLowerInvariant(), string.Empty);
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            builder.Append(c switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                _ => c,
            });
        }

        return NonWord().Replace(builder.ToString(), " ").Trim();
    }

    /// <summary>Shared word tokens (longer than one letter) over the smaller set, in [0, 1].</summary>
    public static decimal Similarity(string a, string b)
    {
        var left = Tokens(a);
        var right = Tokens(b);
        if (left.Count == 0 || right.Count == 0)
        {
            return 0;
        }

        return (decimal)left.Count(right.Contains) / Math.Min(left.Count, right.Count);
    }

    /// <summary>How close a card is to the probe text: 1 when its name contains the probe, else the word similarity.</summary>
    public static decimal Score(string probe, string name, string notes)
    {
        var normalizedProbe = Normalize(probe);
        return normalizedProbe.Length > 0 && Normalize(name).Contains(normalizedProbe, StringComparison.Ordinal)
            ? 1
            : Similarity(probe, $"{name} {notes}");
    }

    private static HashSet<string> Tokens(string text) =>
        [.. Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length > 1)];

    [GeneratedRegex("[ً-ْـ]")]
    private static partial Regex DiacriticsOrTatweel();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}
