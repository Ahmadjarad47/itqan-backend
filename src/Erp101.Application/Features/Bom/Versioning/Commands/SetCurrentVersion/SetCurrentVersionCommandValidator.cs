using FluentValidation;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetCurrentVersion;

internal sealed class SetCurrentVersionCommandValidator : AbstractValidator<SetCurrentVersionCommand>
{
    public SetCurrentVersionCommandValidator() => RuleFor(c => c.VersionId).NotEmpty();
}
