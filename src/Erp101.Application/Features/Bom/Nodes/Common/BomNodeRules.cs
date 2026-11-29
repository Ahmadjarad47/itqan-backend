using Erp101.Application.Common.Validation;
using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class BomNodeRules
{
    public static IRuleBuilderOptions<T, string> NodeName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(BomNode.NameMaxLength);

    public static IRuleBuilderOptions<T, string> NodeDescription<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(BomNode.DescriptionMaxLength);

    /// <summary>B6.</summary>
    public static IRuleBuilderOptions<T, decimal> NodeQuantity<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0).WithMessage("الكمية يجب أن تكون أكبر من صفر.").WithinQuantity();
}
