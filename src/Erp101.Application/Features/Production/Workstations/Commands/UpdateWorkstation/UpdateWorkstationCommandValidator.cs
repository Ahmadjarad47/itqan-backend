using Erp101.Application.Features.Production.Workstations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Workstations.Commands.UpdateWorkstation;

internal sealed class UpdateWorkstationCommandValidator : AbstractValidator<UpdateWorkstationCommand>
{
    public UpdateWorkstationCommandValidator()
    {
        RuleFor(c => c.Code).WorkstationCode();
        RuleFor(c => c.Name).WorkstationName();
        RuleFor(c => c.HourlyRate).HourlyRate();
        RuleFor(c => c.DepartmentId).NotEmpty();
    }
}
