using Erp101.Domain.Production;
using FluentValidation;

namespace Erp101.Application.Features.Production.StationOperations.Common;

/// <summary>Spec 21, S1: field rules shared by the create and update validators.</summary>
internal static class StationOperationRules
{
    public static IRuleBuilderOptions<T, string> StationOperationName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("اكتب اسم العملية.").MaximumLength(StationOperation.NameMaxLength);

    public static IRuleBuilderOptions<T, decimal?> Minutes<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("الدقائق لا يمكن أن تكون سالبة.");
}
