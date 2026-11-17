using Erp101.Application.Features.People.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Employees.Commands.ResetEmployeePassword;

internal sealed class ResetEmployeePasswordCommandValidator : AbstractValidator<ResetEmployeePasswordCommand>
{
    public ResetEmployeePasswordCommandValidator() => RuleFor(c => c.NewPassword).StrongPassword();
}
