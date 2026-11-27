using Erp101.Domain.CustomFields;
using FluentValidation;

namespace Erp101.Application.Features.CustomFields.Definitions.Common;

/// <summary>F1 field rules shared by the create and update validators (the domain checks the options against the type).</summary>
internal static class FieldDefinitionRules
{
    public static IRuleBuilderOptions<T, string> FieldLabel<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("أدخل اسم الحقل.").MaximumLength(FieldDefinition.LabelMaxLength);

    public static IRuleBuilderOptions<T, IReadOnlyList<string>> FieldOptions<T>(this IRuleBuilder<T, IReadOnlyList<string>> rule) =>
        rule.NotNull().Must(o => o is null || o.Count <= FieldDefinition.MaxOptions).WithMessage($"الخيارات حتى {FieldDefinition.MaxOptions}.");

    public static IRuleBuilderOptions<T, string> FieldPlaceholder<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(FieldDefinition.PlaceholderMaxLength);

    public static IRuleBuilderOptions<T, string> FieldUnit<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotNull().MaximumLength(FieldDefinition.UnitMaxLength);
}
