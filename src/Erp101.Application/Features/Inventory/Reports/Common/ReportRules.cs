using FluentValidation;

namespace Erp101.Application.Features.Inventory.Reports.Common;

internal static class ReportRules
{
    /// <summary>A report period from one day to ten years.</summary>
    public static IRuleBuilderOptions<T, int> Days<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, 3650).WithMessage("عدد الأيام من 1 إلى 3650.");
}
