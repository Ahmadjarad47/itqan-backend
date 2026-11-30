using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseAwards;

internal sealed class SetPurchaseAwardsCommandValidator : AbstractValidator<SetPurchaseAwardsCommand>
{
    public SetPurchaseAwardsCommandValidator()
    {
        RuleFor(c => c.Awards).NotNull().Must(a => a.Count <= PurchaseRequest.MaxEntries).WithMessage("عدد الترسيات كبير جداً.");
        RuleForEach(c => c.Awards).NotNull();
    }
}
