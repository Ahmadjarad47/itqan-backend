using Erp101.Domain.Production;
using FluentValidation;

namespace Erp101.Application.Features.Production.Lines.Common;

internal static class LineRules
{
    public static IRuleBuilderOptions<T, string> LineCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Line.CodeMaxLength);

    public static IRuleBuilderOptions<T, string> LineName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Line.NameMaxLength);
}
