using Erp101.Application.Features.People.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Auth.Commands.ChangeMyPassword;

internal sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(c => c.CurrentPassword).NotEmpty();
        RuleFor(c => c.NewPassword).StrongPassword()
            .NotEqual(c => c.CurrentPassword).WithMessage("كلمة السر الجديدة يجب أن تختلف عن الحالية.");
    }
}
