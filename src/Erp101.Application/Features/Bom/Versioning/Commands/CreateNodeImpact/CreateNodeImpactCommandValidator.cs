using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeImpact;

internal sealed class CreateNodeImpactCommandValidator : AbstractValidator<CreateNodeImpactCommand>
{
    public CreateNodeImpactCommandValidator()
    {
        RuleFor(c => c.Description).NotEmpty().WithMessage("وصف التأثير مطلوب.")
            .MaximumLength(NodeImpact.DescriptionMaxLength).WithMessage($"الوصف أطول من {NodeImpact.DescriptionMaxLength} حرفاً.");
        RuleFor(c => c.AffectedNodeId).NotEqual(c => c.InfluencerNodeId).WithMessage("المؤثر والمتأثر لازم يكونوا مكوّنين مختلفين.");
    }
}
