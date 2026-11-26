using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseQuality;

internal sealed class SetPurchaseQualityCommandValidator : AbstractValidator<SetPurchaseQualityCommand>
{
    public SetPurchaseQualityCommandValidator()
    {
        RuleFor(c => c.Result).IsInEnum().When(c => c.Result is not null);
        RuleFor(c => c.CorrectiveAction).MaximumLength(PurchaseRequest.CorrectiveActionMaxLength);
    }
}
