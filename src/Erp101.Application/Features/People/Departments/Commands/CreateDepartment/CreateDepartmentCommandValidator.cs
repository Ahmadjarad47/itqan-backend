using Erp101.Application.Features.People.Departments.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Departments.Commands.CreateDepartment;

internal sealed class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator()
    {
        RuleFor(c => c.Name).DepartmentName();
        RuleFor(c => c.Icon).DepartmentIcon();
    }
}
