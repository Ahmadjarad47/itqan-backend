using Erp101.Domain.Production;
using FluentValidation;

namespace Erp101.Application.Features.Production.Workstations.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class WorkstationRules
{
    /// <summary>The code is optional: blank means "generate one" (create) or "keep it" (update).</summary>
    public static IRuleBuilderOptions<T, string?> WorkstationCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Workstation.CodeMaxLength);

    public static IRuleBuilderOptions<T, string> WorkstationName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Workstation.NameMaxLength);

    public static IRuleBuilderOptions<T, decimal> HourlyRate<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("سعر الساعة لا يمكن أن يكون سالباً.");
}
