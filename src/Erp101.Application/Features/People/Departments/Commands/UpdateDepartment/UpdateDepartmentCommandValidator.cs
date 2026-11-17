using Erp101.Application.Features.People.Departments.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Departments.Commands.UpdateDepartment;

internal sealed class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentCommandValidator()
    {
        RuleFor(c => c.Name).DepartmentName();
        RuleFor(c => c.Icon).DepartmentIcon();
    }
}
