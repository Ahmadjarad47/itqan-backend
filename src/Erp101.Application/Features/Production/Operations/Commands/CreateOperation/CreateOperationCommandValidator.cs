using Erp101.Application.Features.Production.Operations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Operations.Commands.CreateOperation;

internal sealed class CreateOperationCommandValidator : AbstractValidator<CreateOperationCommand>
{
    public CreateOperationCommandValidator()
    {
        RuleFor(c => c.Sequence).Sequence();
        RuleFor(c => c.Name).MaximumLength(Domain.Production.RoutingOperation.NameMaxLength);
        RuleFor(c => c.Description).OperationText();
        RuleFor(c => c.Instructions).OperationText();
        RuleFor(c => c.Subcontractor).Subcontractor();
        RuleFor(c => c.Location).IsInEnum();
        RuleFor(c => c.CompanyHourlyRate).NotNegative();
        RuleFor(c => c.ExternalUnitCost).NotNegative();
        RuleFor(c => c.PlannedHours).NotNegative();
        RuleFor(c => c.SetupMinutes).NotNegative();
        RuleFor(c => c.RunMinutesPerUnit).NotNegative();
        RuleForEach(c => c.Inputs).OperationInputs();
    }
}
