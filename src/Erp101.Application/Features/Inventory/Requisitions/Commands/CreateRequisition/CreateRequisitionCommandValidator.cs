using Erp101.Application.Features.Inventory.Requisitions.Common;
using Erp101.Domain.Inventory;
using FluentValidation;

namespace Erp101.Application.Features.Inventory.Requisitions.Commands.CreateRequisition;

internal sealed class CreateRequisitionCommandValidator : AbstractValidator<CreateRequisitionCommand>
{
    public CreateRequisitionCommandValidator()
    {
        RuleFor(c => c.Origin).IsInEnum();
        RuleFor(c => c.Number)
            .NotEmpty().When(c => c.Origin == RequisitionOrigin.Paper).WithMessage("أدخل رقم الطلب الورقي.")
            .MaximumLength(Requisition.NumberMaxLength);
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
