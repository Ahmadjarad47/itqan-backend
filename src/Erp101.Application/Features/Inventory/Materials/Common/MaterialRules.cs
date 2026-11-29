using Erp101.Application.Common.Validation;
using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Materials.Common;

/// <summary>Field rules shared by the card validators (M3).</summary>
internal static class MaterialRules
{
    public static IRuleBuilderOptions<T, string> MaterialName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Material.NameMaxLength);

    public static IRuleBuilderOptions<T, string?> MaterialCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Material.CodeMaxLength);

    public static IRuleBuilderOptions<T, string> Notes<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Material.NotesMaxLength);

    public static IRuleBuilderOptions<T, decimal> NotNegative<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("القيمة لا يمكن أن تكون سالبة.").WithinPrice();

    public static IRuleBuilderOptions<T, decimal> Positive<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0).WithMessage("الكمية يجب أن تكون أكبر من صفر.").WithinQuantity();

    /// <summary>M3: the maximum, when set, is not below the minimum.</summary>
    public static IRuleBuilderOptions<T, decimal> MaxStock<T>(this IRuleBuilder<T, decimal> rule, Func<T, decimal> min) =>
        rule.GreaterThanOrEqualTo(0).WithinQuantity()
            .Must((item, max) => max == 0 || max >= min(item))
            .WithMessage("الحد الأقصى يجب ألا يكون أقل من الحد الأدنى.");
}
