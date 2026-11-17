using Erp101.Application.Features.Production.Workstations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Workstations.Commands.CreateWorkstation;

internal sealed class CreateWorkstationCommandValidator : AbstractValidator<CreateWorkstationCommand>
{
    public CreateWorkstationCommandValidator()
    {
        RuleFor(c => c.Code).WorkstationCode();
        RuleFor(c => c.Name).WorkstationName();
        RuleFor(c => c.HourlyRate).HourlyRate();
        RuleFor(c => c.DepartmentId).NotEmpty();
    }
}
