using Erp101.Domain.Common;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Costing.Queries.GetProjectCosting;

internal sealed class GetProjectCostingQueryValidator : AbstractValidator<GetProjectCostingQuery>
{
    public const int MaxPrices = 500;

    public GetProjectCostingQueryValidator()
    {
        RuleFor(q => q.MaterialPrices).Must(p => p.Count <= MaxPrices).WithMessage($"لا يمكن تغيير أكثر من {MaxPrices} سعر دفعة واحدة.");
        RuleForEach(q => q.MaterialPrices)
            .Must(p => p.UnitCost is >= 0 and <= Limits.MaxQuantity)
            .WithMessage("سعر المادة يجب أن يكون رقماً موجباً ضمن الحدود.");
    }
}
