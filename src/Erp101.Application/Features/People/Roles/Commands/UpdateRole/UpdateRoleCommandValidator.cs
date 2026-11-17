using Erp101.Application.Features.People.Roles.Common;
using FluentValidation;

namespace Erp101.Application.Features.People.Roles.Commands.UpdateRole;

internal sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(c => c.Name).RoleName();
        RuleFor(c => c.Description).RoleDescription();
        RuleFor(c => c.Color).RoleColor();
    }
}
