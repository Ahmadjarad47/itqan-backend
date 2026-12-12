using FluentValidation;

namespace Erp101.Application.Features.Production.StationOperations.Commands.CopyStationOperations;

internal sealed class CopyStationOperationsCommandValidator : AbstractValidator<CopyStationOperationsCommand>
{
    public CopyStationOperationsCommandValidator()
    {
        RuleFor(c => c.WorkstationId).NotEmpty();
        RuleFor(c => c.OperationIds).NotEmpty().WithMessage("اختر عملية واحدة على الأقل للنسخ.");
    }
}
