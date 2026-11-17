using Erp101.Application.Features.People.Employees.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Employees.Commands.UpdateEmployee;

internal sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator()
    {
        RuleFor(c => c.Name).EmployeeName();
        RuleFor(c => c.Title).EmployeeTitle();
        RuleFor(c => c.Email).EmployeeEmail();
        RuleFor(c => c.DepartmentId).NotEmpty();
        RuleFor(c => c.RoleId).NotEmpty();
    }
}
