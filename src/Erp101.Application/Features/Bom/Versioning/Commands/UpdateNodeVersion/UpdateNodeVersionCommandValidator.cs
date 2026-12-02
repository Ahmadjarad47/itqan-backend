using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Versioning.Commands.UpdateNodeVersion;

internal sealed class UpdateNodeVersionCommandValidator : AbstractValidator<UpdateNodeVersionCommand>
{
    public UpdateNodeVersionCommandValidator() =>
        RuleFor(c => c.Description).MaximumLength(NodeVersion.DescriptionMaxLength).WithMessage($"الوصف أطول من {NodeVersion.DescriptionMaxLength} حرفاً.");
}
