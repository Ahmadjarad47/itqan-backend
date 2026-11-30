using Erp101.Domain.Procurement;
using Erp101.Application.Features.Procurement.Purchases.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchase;

internal sealed class UpdatePurchaseCommandValidator : AbstractValidator<UpdatePurchaseCommand>
{
    public UpdatePurchaseCommandValidator()
    {
        RuleFor(c => c.Title).PurchaseTitle();
        RuleFor(c => c.Quantity).PurchaseQuantity();
        RuleFor(c => c.Unit).IsInEnum();
        RuleFor(c => c.Priority).IsInEnum();
        RuleFor(c => c.EtaRevisionReason).MaximumLength(EtaRevision.ReasonMaxLength);
    }
}
