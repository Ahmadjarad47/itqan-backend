using Erp101.Domain.Organization;
using FluentValidation;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.UpdateSerialUnit;

internal sealed class UpdateSerialUnitCommandValidator : AbstractValidator<UpdateSerialUnitCommand>
{
    public UpdateSerialUnitCommandValidator()
    {
        RuleFor(c => c.Status).IsInEnum();
        RuleFor(c => c.Note).NotNull().MaximumLength(SerialUnit.NoteMaxLength);
    }
}
