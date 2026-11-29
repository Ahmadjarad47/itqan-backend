using FluentValidation;

namespace Erp101.Application.Features.Inventory.Materials.Queries.GetMaterials;

internal sealed class GetMaterialsQueryValidator : AbstractValidator<GetMaterialsQuery>
{
    public GetMaterialsQueryValidator()
    {
        RuleFor(q => q.Sort)
            .Must(sort => sort is null || GetMaterialsQuery.Sorts.Contains(sort))
            .WithMessage($"sort غير صالح. القيم المسموحة: {string.Join("، ", GetMaterialsQuery.Sorts)}.");
    }
}
