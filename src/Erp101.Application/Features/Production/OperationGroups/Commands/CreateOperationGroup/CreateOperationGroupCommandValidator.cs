using Erp101.Application.Features.Production.OperationGroups.Common;
using FluentValidation;

namespace Erp101.Application.Features.Production.OperationGroups.Commands.CreateOperationGroup;

internal sealed class CreateOperationGroupCommandValidator : AbstractValidator<CreateOperationGroupCommand>
{
    public CreateOperationGroupCommandValidator()
    {
        RuleFor(c => c.OperationIds).NotNull().Must(ids => ids.Count is >= 2 and <= 100).WithMessage("اختر عمليتين على الأقل.");
        RuleFor(c => c.OperationIds).Must(ids => ids.Distinct().Count() == ids.Count).WithMessage("لا تتكرر العملية.");
        RuleFor(c => c.UnitCost).GroupCost();
    }
}
