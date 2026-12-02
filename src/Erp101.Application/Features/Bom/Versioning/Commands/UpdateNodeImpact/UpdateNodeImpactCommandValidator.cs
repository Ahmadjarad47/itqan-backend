using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeImpact;

internal sealed class UpdateNodeImpactCommandValidator : AbstractValidator<UpdateNodeImpactCommand>
{
    public UpdateNodeImpactCommandValidator() =>
        RuleFor(c => c.Description).NotEmpty().WithMessage("وصف التأثير مطلوب.")
            .MaximumLength(NodeImpact.DescriptionMaxLength).WithMessage($"الوصف أطول من {NodeImpact.DescriptionMaxLength} حرفاً.");
}
