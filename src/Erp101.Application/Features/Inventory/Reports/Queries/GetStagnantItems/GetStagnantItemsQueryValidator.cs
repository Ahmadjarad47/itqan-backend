using Erp101.Application.Features.Inventory.Reports.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetStagnantItems;

internal sealed class GetStagnantItemsQueryValidator : AbstractValidator<GetStagnantItemsQuery>
{
    public GetStagnantItemsQueryValidator()
    {
        RuleFor(q => q.Days).Days();
    }
}
