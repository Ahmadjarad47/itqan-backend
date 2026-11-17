using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class ProjectRules
{
    public static IRuleBuilderOptions<T, string> ProjectName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Project.NameMaxLength);

    public static IRuleBuilderOptions<T, string> ProjectCustomer<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Project.CustomerMaxLength);

    /// <summary>P3.</summary>
    public static IRuleBuilderOptions<T, int> ProductionQuantity<T>(this IRuleBuilder<T, int> rule) =>
        rule.GreaterThanOrEqualTo(1).WithMessage("كمية الإنتاج يجب أن تكون 1 على الأقل.");
}
