using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.CatalogOptions.Common;

internal static class CatalogOptionRules
{
    public static IRuleBuilderOptions<T, string> OptionName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(CatalogOption.NameMaxLength);

    /// <summary>Short code used to build item codes, letters and digits only.</summary>
    public static IRuleBuilderOptions<T, string> OptionCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(CatalogOption.CodeMaxLength).Matches("^[A-Za-z0-9]+$")
            .WithMessage("رمز الخيار حروف لاتينية وأرقام فقط، لأنه يدخل في رموز البطاقات.");
}
