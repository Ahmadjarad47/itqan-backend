using Erp101.Application.Features.Production.Operations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Operations.Commands.UpdateOperationProgress;

internal sealed class UpdateOperationProgressCommandValidator : AbstractValidator<UpdateOperationProgressCommand>
{
    public UpdateOperationProgressCommandValidator()
    {
        RuleFor(c => c.ProgressMode).IsInEnum();
        RuleFor(c => c.ProgressPercent).Percent();
        RuleFor(c => c.CompletedQuantity).NotNegative();
        RuleFor(c => c.ActualHours).NotNegative();
        RuleFor(c => c.DelayReason).NotNull().OperationText();
    }
}
