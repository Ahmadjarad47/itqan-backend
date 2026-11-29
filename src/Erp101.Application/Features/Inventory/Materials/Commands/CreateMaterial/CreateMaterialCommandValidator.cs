using Erp101.Application.Features.Inventory.Materials.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Materials.Commands.CreateMaterial;

internal sealed class CreateMaterialCommandValidator : AbstractValidator<CreateMaterialCommand>
{
    private const int MaxPlaces = 50;

    public CreateMaterialCommandValidator()
    {
        RuleFor(c => c.Code).MaterialCode();
        RuleFor(c => c.Name).MaterialName();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Unit).IsInEnum();
        RuleFor(c => c.CostMethod).IsInEnum();
        RuleFor(c => c.MarginType).IsInEnum();
        RuleFor(c => c.MinStock).NotNegative();
        RuleFor(c => c.MaxStock).MaxStock(c => c.MinStock);
        RuleFor(c => c.MarginValue).NotNegative();
        RuleFor(c => c.UnitCost).NotNegative();
        RuleFor(c => c.Notes).Notes();
        RuleFor(c => c.Opening).NotNull()
            .Must(list => list.Count <= MaxPlaces).WithMessage($"لا يتجاوز الرصيد الافتتاحي {MaxPlaces} مكان.");
        RuleFor(c => c.Storage).NotNull()
            .Must(list => list.Count <= MaxPlaces).WithMessage($"لا تتجاوز أماكن التخزين {MaxPlaces}.");
        RuleForEach(c => c.Opening).ChildRules(o =>
        {
            o.RuleFor(x => x.WarehouseId).NotEmpty();
            o.RuleFor(x => x.Quantity).Positive();
            o.RuleFor(x => x.UnitCost).NotNegative();
        });
        RuleForEach(c => c.Storage).ChildRules(s => s.RuleFor(x => x.WarehouseId).NotEmpty());
    }
}
