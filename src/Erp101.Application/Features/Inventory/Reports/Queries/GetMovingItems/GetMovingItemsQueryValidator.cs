using Erp101.Application.Features.Inventory.Reports.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetMovingItems;

internal sealed class GetMovingItemsQueryValidator : AbstractValidator<GetMovingItemsQuery>
{
    public GetMovingItemsQueryValidator()
    {
        RuleFor(q => q.Days).Days();
        RuleFor(q => q.Limit).InclusiveBetween(1, 100);
    }
}
