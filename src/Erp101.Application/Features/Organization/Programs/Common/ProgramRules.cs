using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.Programs.Common;

/// <summary>Field rules shared by the create and update validators.</summary>
internal static class ProgramRules
{
    public static IRuleBuilderOptions<T, string> ProgramCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Program.CodeMaxLength);

    public static IRuleBuilderOptions<T, string> ProgramName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Program.NameMaxLength);

    public static IRuleBuilderOptions<T, string> ProgramDescription<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(Program.DescriptionMaxLength);
}
