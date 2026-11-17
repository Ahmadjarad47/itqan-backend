using Erp101.Application.Features.People.Roles.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Roles.Commands.CreateRole;

internal sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(c => c.Name).RoleName();
        RuleFor(c => c.Description).RoleDescription();
        RuleFor(c => c.Color).RoleColor();
    }
}
