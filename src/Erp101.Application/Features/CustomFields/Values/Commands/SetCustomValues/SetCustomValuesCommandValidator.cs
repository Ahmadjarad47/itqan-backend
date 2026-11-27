using FluentValidation;

namespace Erp101.Application.Features.CustomFields.Values.Commands.SetCustomValues;

internal sealed class SetCustomValuesCommandValidator : AbstractValidator<SetCustomValuesCommand>
{
    public SetCustomValuesCommandValidator()
    {
        RuleFor(c => c.Entity).IsInEnum();
        RuleFor(c => c.Values).NotNull();
    }
}
