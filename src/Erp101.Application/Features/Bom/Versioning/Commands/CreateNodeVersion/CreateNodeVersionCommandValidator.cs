using Erp101.Domain.Bom;
using FluentValidation;

namespace Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeVersion;

internal sealed class CreateNodeVersionCommandValidator : AbstractValidator<CreateNodeVersionCommand>
{
    public CreateNodeVersionCommandValidator() =>
        RuleFor(c => c.Description).MaximumLength(NodeVersion.DescriptionMaxLength).WithMessage($"الوصف أطول من {NodeVersion.DescriptionMaxLength} حرفاً.");
}
