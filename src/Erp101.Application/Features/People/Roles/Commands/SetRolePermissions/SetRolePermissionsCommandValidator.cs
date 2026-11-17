using FluentValidation;

namespace Erp101.Application.Features.People.Roles.Commands.SetRolePermissions;

internal sealed class SetRolePermissionsCommandValidator : AbstractValidator<SetRolePermissionsCommand>
{
    public SetRolePermissionsCommandValidator() => RuleFor(c => c.Permissions).NotNull();
}
