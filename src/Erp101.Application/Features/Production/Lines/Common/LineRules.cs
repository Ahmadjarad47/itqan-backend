using Erp101.Domain.Production;
using FluentValidation;

namespace Erp101.Application.Features.Production.Lines.Common;

internal static class LineRules
{
    /// <summary>The code is optional: blank means "generate one" (create) or "keep it" (update).</summary>
    public static IRuleBuilderOptions<T, string?> LineCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(Line.CodeMaxLength);

    public static IRuleBuilderOptions<T, string> LineName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Line.NameMaxLength);
}
