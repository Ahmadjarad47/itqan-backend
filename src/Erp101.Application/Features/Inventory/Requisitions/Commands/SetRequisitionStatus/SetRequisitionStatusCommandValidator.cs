using FluentValidation;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.SetRequisitionStatus;

internal sealed class SetRequisitionStatusCommandValidator : AbstractValidator<SetRequisitionStatusCommand>
{
    public SetRequisitionStatusCommandValidator()
    {
        RuleFor(c => c.Status).IsInEnum();
    }
}
