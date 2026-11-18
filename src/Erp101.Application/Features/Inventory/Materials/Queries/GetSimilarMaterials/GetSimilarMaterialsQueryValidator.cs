using FluentValidation;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetSimilarMaterials;

internal sealed class GetSimilarMaterialsQueryValidator : AbstractValidator<GetSimilarMaterialsQuery>
{
    public GetSimilarMaterialsQueryValidator()
    {
        RuleFor(q => q.Text).NotEmpty().MaximumLength(200);
    }
}
