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

    /// <summary>
    /// The share of the probe's tokens found in the other text, in [0, 1]. Numbers count even when one digit long: "صاج 3" is a
    /// 3 mm sheet, so a 2 mm sheet matches half of it, not all of it (dividing by the smaller set made every "صاج" a 100% match).
    /// </summary>
    public static decimal Similarity(string probe, string text)
    {
        var wanted = Tokens(probe);
        var found = Tokens(text);
        if (wanted.Count == 0 || found.Count == 0)
        {
            return 0;
        }

        return (decimal)wanted.Count(found.Contains) / wanted.Count;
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
        [.. Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length > 1 || char.IsDigit(t[0]))];

    [GeneratedRegex("[ً-ْـ]")]
    private static partial Regex DiacriticsOrTatweel();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();
}
