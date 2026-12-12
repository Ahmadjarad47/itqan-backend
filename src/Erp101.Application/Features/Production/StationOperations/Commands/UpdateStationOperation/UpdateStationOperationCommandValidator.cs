using Erp101.Application.Features.Production.StationOperations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.StationOperations.Commands.UpdateStationOperation;

internal sealed class UpdateStationOperationCommandValidator : AbstractValidator<UpdateStationOperationCommand>
{
    public UpdateStationOperationCommandValidator()
    {
        RuleFor(c => c.WorkstationId).NotEmpty();
        RuleFor(c => c.Name).StationOperationName();
        RuleFor(c => c.SetupMinutes).Minutes();
        RuleFor(c => c.RunMinutesPerUnit).Minutes();
    }
}
