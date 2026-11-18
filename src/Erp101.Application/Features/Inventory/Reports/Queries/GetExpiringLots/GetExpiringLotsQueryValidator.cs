using Erp101.Application.Features.Inventory.Reports.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Reports.Queries.GetExpiringLots;

internal sealed class GetExpiringLotsQueryValidator : AbstractValidator<GetExpiringLotsQuery>
{
    public GetExpiringLotsQueryValidator()
    {
        RuleFor(q => q.Days).Days();
    }
}
