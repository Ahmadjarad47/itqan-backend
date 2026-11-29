using Erp101.Application.Common.Validation;
using Erp101.Application.Features.Production.Operations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperation;

internal sealed class UpdateOperationCommandValidator : AbstractValidator<UpdateOperationCommand>
{
    public UpdateOperationCommandValidator()
    {
        RuleFor(c => c.Sequence).Sequence();
        RuleFor(c => c.Name).OperationName();
        RuleFor(c => c.Description).NotNull().OperationText();
        RuleFor(c => c.Instructions).NotNull().OperationText();
        RuleFor(c => c.Subcontractor).NotNull().Subcontractor();
        RuleFor(c => c.Location).IsInEnum();
        RuleFor(c => c.CompanyHourlyRate).NotNegative();
        RuleFor(c => c.ExternalUnitCost).NotNegative();
        RuleFor(c => c.PlannedHours).NotNegative();
        RuleFor(c => c.SetupMinutes).NotNegative();
        RuleFor(c => c.RunMinutesPerUnit).NotNegative();
        RuleFor(c => c.Inputs).NotNull();
        RuleForEach(c => c.Inputs).OperationInputs();
        RuleFor(c => c.Consumables).NotNull();
        RuleForEach(c => c.Consumables).ChildRules(c =>
        {
            c.RuleFor(x => x.MaterialId).NotEmpty();
            c.RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("كمية المستهلك يجب أن تكون أكبر من صفر.").WithinQuantity();
        });
    }
}
