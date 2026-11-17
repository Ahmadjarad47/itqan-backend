using Erp101.Application.Features.Production.Operations.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.Operations.Commands.RejectOperationQuality;

internal sealed class RejectOperationQualityCommandValidator : AbstractValidator<RejectOperationQualityCommand>
{
    public RejectOperationQualityCommandValidator()
    {
        RuleFor(c => c.ReworkSequence).Sequence();
        RuleFor(c => c.Note).NotEmpty().OperationText();
    }
}
