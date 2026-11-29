using Erp101.Domain.Common;
using FluentValidation;

namespace Erp101.Application.Common.Validation;

/// <summary>
/// Upper bounds and precision for numbers. A value with more decimals than the column keeps is refused: the balance and the
/// movement would be rounded separately and stop agreeing.
/// </summary>
internal static class NumberRules
{
    private const int Digits = 18;

    public static IRuleBuilderOptions<T, decimal> WithinQuantity<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.LessThanOrEqualTo(Limits.MaxQuantity).PrecisionScale(Digits, Limits.Scale, true);

    public static IRuleBuilderOptions<T, decimal> WithinPrice<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.LessThanOrEqualTo(Limits.MaxPrice).PrecisionScale(Digits, Limits.Scale, true);

    public static IRuleBuilderOptions<T, decimal?> WithinPrice<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.LessThanOrEqualTo(Limits.MaxPrice).PrecisionScale(Digits, Limits.Scale, true);
}
