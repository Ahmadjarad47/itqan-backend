using Erp101.Application.Features.Production.Workstations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Workstations.Commands.AddWorkstationRate;

internal sealed class AddWorkstationRateCommandValidator : AbstractValidator<AddWorkstationRateCommand>
{
    public AddWorkstationRateCommandValidator()
    {
        RuleFor(c => c.Rate).HourlyRate();
        RuleFor(c => c.EffectiveFrom).NotEmpty();
    }
}
