using Erp101.Application.Features.Inventory.Materials.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Materials.Commands.UpdateMaterial;

internal sealed class UpdateMaterialCommandValidator : AbstractValidator<UpdateMaterialCommand>
{
    public UpdateMaterialCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaterialCode();
        RuleFor(c => c.Name).MaterialName();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Unit).IsInEnum();
        RuleFor(c => c.CostMethod).IsInEnum();
        RuleFor(c => c.MarginType).IsInEnum();
        RuleFor(c => c.MinStock).NotNegative();
        RuleFor(c => c.MaxStock).MaxStock(c => c.MinStock);
        RuleFor(c => c.MarginValue).NotNegative();
        RuleFor(c => c.Notes).Notes();
    }
}
