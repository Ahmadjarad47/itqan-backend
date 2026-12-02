using Erp101.Domain.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.OperationGroups.Common;

internal static class OperationGroupRules
{
    public static IRuleBuilderOptions<T, decimal> GroupCost<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.GreaterThanOrEqualTo(0).WithMessage("تكلفة المجموعة لا يمكن أن تكون سالبة.").LessThanOrEqualTo(Limits.MaxPrice);
}
