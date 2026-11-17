using Erp101.Domain.People;
using FluentValidation;

namespace Erp101.Application.Features.People.Roles.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class RoleRules
{
    public static IRuleBuilderOptions<T, string> RoleName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Role.NameMaxLength);

    public static IRuleBuilderOptions<T, string> RoleDescription<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Role.DescriptionMaxLength);

    public static IRuleBuilderOptions<T, string> RoleColor<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(Role.IsValidColor).WithMessage("اللون يجب أن يكون بصيغة #RRGGBB.");
}
