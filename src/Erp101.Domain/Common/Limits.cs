namespace Erp101.Domain.Common;

/// <summary>
/// The largest numbers a user may enter. Columns are numeric(18,4), and products and sums of larger values leave the range of
/// <see cref="decimal"/>, which would break every page that adds them up.
/// </summary>
public static class Limits
{
    public const decimal MaxQuantity = 99_999_999m;
    public const decimal MaxPrice = 999_999_999m;

    /// <summary>Decimal places the quantity and price columns keep.</summary>
    public const int Scale = 4;
}
