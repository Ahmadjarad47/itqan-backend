using Erp101.Application.Common.Validation;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetNodeMaterials;

internal sealed class SetNodeMaterialsCommandValidator : AbstractValidator<SetNodeMaterialsCommand>
{
    public SetNodeMaterialsCommandValidator()
    {
        RuleFor(c => c.Materials).NotNull()
            .Must(list => list.Count <= 100).WithMessage("لا تتجاوز مواد المكوّن 100.")
            .Must(list => list.Select(m => m.MaterialId).Distinct().Count() == list.Count)
            .WithMessage("كل مادة تُذكر مرة واحدة فقط."); // P6
        RuleForEach(c => c.Materials).ChildRules(m =>
        {
            m.RuleFor(x => x.MaterialId).NotEmpty();
            m.RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("الكمية يجب أن تكون أكبر من صفر.").WithinQuantity();
        });
    }
}
