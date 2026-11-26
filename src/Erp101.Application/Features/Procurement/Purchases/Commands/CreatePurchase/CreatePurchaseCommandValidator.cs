using Erp101.Application.Features.Procurement.Purchases.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.CreatePurchase;

internal sealed class CreatePurchaseCommandValidator : AbstractValidator<CreatePurchaseCommand>
{
    public CreatePurchaseCommandValidator()
    {
        RuleFor(c => c.Title).PurchaseTitle();
        RuleFor(c => c.Quantity).PurchaseQuantity();
        RuleFor(c => c.Unit).IsInEnum();
        RuleFor(c => c.Priority).IsInEnum();
    }
}
