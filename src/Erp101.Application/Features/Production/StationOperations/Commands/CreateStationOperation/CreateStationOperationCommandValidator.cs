using Erp101.Application.Features.Production.StationOperations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.StationOperations.Commands.CreateStationOperation;

internal sealed class CreateStationOperationCommandValidator : AbstractValidator<CreateStationOperationCommand>
{
    public CreateStationOperationCommandValidator()
    {
        RuleFor(c => c.WorkstationId).NotEmpty();
        RuleFor(c => c.Name).StationOperationName();
        RuleFor(c => c.SetupMinutes).Minutes();
        RuleFor(c => c.RunMinutesPerUnit).Minutes();
    }
}
