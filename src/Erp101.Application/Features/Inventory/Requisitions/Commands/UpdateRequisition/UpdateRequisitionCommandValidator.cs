using Erp101.Application.Features.Inventory.Requisitions.Common;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.UpdateRequisition;

internal sealed class UpdateRequisitionCommandValidator : AbstractValidator<UpdateRequisitionCommand>
{
    public UpdateRequisitionCommandValidator()
    {
        RuleFor(c => c.Requester)
            .Requester()
            .NotEmpty().When(c => c.DepartmentId is null).WithMessage("حدد الجهة أو مقدم الطلب.");
        RuleFor(c => c.RequestDate).NotEmpty();
        RuleFor(c => c.DueDate).GreaterThanOrEqualTo(c => c.RequestDate).WithMessage("تاريخ التسليم قبل تاريخ الطلب.");
        RuleFor(c => c.Notes).Notes();
        RuleFor(c => c.Lines).RequisitionLines();
        RuleForEach(c => c.Lines).ValidLine();
    }
}
