using Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterialsFull;

internal sealed class GetMaterialsFullQueryValidator : AbstractValidator<GetMaterialsFullQuery>
{
    public GetMaterialsFullQueryValidator()
    {
        RuleFor(q => q.Filter).SetValidator(new GetMaterialsQueryValidator());
    }
}
