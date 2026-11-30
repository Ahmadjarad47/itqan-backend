using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardOrder;

internal sealed class SetAwardOrderCommandValidator : AbstractValidator<SetAwardOrderCommand>
{
    public SetAwardOrderCommandValidator()
    {
        RuleFor(c => c.Date).NotEmpty().WithMessage("أدخل تاريخ أمر الشراء.");
        RuleFor(c => c.Note).MaximumLength(PurchaseAward.NoteMaxLength);
    }
}
