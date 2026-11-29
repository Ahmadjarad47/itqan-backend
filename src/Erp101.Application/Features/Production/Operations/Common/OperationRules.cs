using Erp101.Application.Common.Validation;
using Erp101.Domain.Common;
using Erp101.Domain.Production;
using FluentValidation;

namespace Erp101.Application.Features.Production.Operations.Common;

/// <summary>Field rules shared by the operation validators (R4).</summary>
internal static class OperationRules
{
    public static IRuleBuilderOptions<T, string> OperationName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(RoutingOperation.NameMaxLength);

    public static IRuleBuilderOptions<T, string?> OperationText<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(RoutingOperation.TextMaxLength);

    public static IRuleBuilderOptions<T, string?> Subcontractor<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(RoutingOperation.SubcontractorMaxLength);

    public static IRuleBuilderOptions<T, decimal> NotNegative<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("القيمة لا يمكن أن تكون سالبة.").LessThanOrEqualTo(Limits.MaxPrice);

    public static IRuleBuilderOptions<T, decimal?> NotNegative<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("القيمة لا يمكن أن تكون سالبة.").LessThanOrEqualTo(Limits.MaxPrice);

    public static IRuleBuilderOptions<T, int> Sequence<T>(this IRuleBuilder<T, int> rule) =>
        rule.GreaterThanOrEqualTo(1).WithMessage("رقم التسلسل يجب أن يكون 1 على الأقل.");

    public static IRuleBuilderOptions<T, int?> Sequence<T>(this IRuleBuilder<T, int?> rule) =>
        rule.GreaterThanOrEqualTo(1).WithMessage("رقم التسلسل يجب أن يكون 1 على الأقل.");

    public static IRuleBuilderOptions<T, decimal> Percent<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.InclusiveBetween(0, 100).WithMessage("نسبة التقدّم يجب أن تكون بين 0 و100.");

    /// <summary>R10: each input has a known kind, a reference and a positive quantity.</summary>
    public static void OperationInputs<T>(this IRuleBuilderInitialCollection<T, OperationInputData> rule) =>
        rule.ChildRules(input =>
        {
            input.RuleFor(i => i.Kind).IsInEnum();
            input.RuleFor(i => i.RefId).NotEmpty();
            input.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("كمية المُدخل يجب أن تكون أكبر من صفر.").WithinQuantity();
        });
}
