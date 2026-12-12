using FluentValidation;

namespace Erp101.Application.Features.Production.StationOperations.Commands.MoveStationOperation;

internal sealed class MoveStationOperationCommandValidator : AbstractValidator<MoveStationOperationCommand>
{
    public MoveStationOperationCommandValidator() =>
        RuleFor(c => c.Step).Must(step => step is -1 or 1).WithMessage("الخطوة 1 أو -1.");
}
