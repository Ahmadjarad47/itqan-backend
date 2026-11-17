using Erp101.Application.Features.People.Common;
using Erp101.Application.Features.People.Employees.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Employees.Commands.CreateEmployee;

internal sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(c => c.Name).EmployeeName();
        RuleFor(c => c.Title).EmployeeTitle();
        RuleFor(c => c.Email).EmployeeEmail();
        RuleFor(c => c.DepartmentId).NotEmpty();
        RuleFor(c => c.RoleId).NotEmpty();
        RuleFor(c => c.Password).StrongPassword();
    }
}
