using Erp101.Application.Common.Validation;
using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Stock.Common;

/// <summary>S1 and text limits shared by the movement validators.</summary>
internal static class StockRules
{
    public static IRuleBuilderOptions<T, decimal> Quantity<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThan(0).WithMessage("الكمية يجب أن تكون أكبر من صفر.").WithinQuantity();

    public static IRuleBuilderOptions<T, decimal> Price<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("السعر لا يمكن أن يكون سالباً.").WithinPrice();

    public static IRuleBuilderOptions<T, decimal?> Price<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("السعر لا يمكن أن يكون سالباً.").WithinPrice();

    public static IRuleBuilderOptions<T, string> DocumentNo<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(StockMovement.DocumentMaxLength);

    public static IRuleBuilderOptions<T, string> Reference<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(StockMovement.ReferenceMaxLength);
}
