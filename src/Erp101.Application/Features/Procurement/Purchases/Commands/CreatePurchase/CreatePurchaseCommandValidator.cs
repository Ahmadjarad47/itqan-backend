using Erp101.Domain.Procurement;
using Erp101.Application.Features.Procurement.Purchases.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.CreatePurchase;

internal sealed class CreatePurchaseCommandValidator : AbstractValidator<CreatePurchaseCommand>
{
    public CreatePurchaseCommandValidator()
    {
        When(c => c.NodeId is null, () =>
        {
            RuleFor(c => c.Title).PurchaseTitle();
            RuleFor(c => c.Quantity).PurchaseQuantity();
            RuleFor(c => c.Unit).IsInEnum();
        });
        RuleFor(c => c.MaterialId).Null().When(c => c.NodeId is not null).WithMessage("طلب المكوّن لا يكون طلب تزويد بطاقة.");
        RuleFor(c => c.Note).MaximumLength(PurchaseStage.NoteMaxLength);
        RuleFor(c => c.Priority).IsInEnum();
    }
}
