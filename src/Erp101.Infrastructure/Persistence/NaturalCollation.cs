using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence;

/// <summary>
/// An ICU collation that compares the digits inside a text as numbers ("M-9" before "M-10") and orders letters without
/// regard to case first: what <c>CodeComparer</c> does in memory, but usable by ORDER BY and indexes. It is deterministic,
/// so equality, uniqueness and LIKE behave as before.
/// </summary>
internal static class NaturalCollation
{
    public const string Name = "natural_text";

    public static void Define(ModelBuilder builder) =>
        builder.HasCollation(name: Name, locale: "und-u-kn-true", provider: "icu", deterministic: true);
}
