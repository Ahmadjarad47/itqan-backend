using Erp101.Domain.People;
using FluentValidation;

namespace Erp101.Application.Features.People.Auth.Commands.Login;

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().MaximumLength(Employee.EmailMaxLength);
        RuleFor(c => c.Password).NotEmpty().MaximumLength(128);
    }
}
