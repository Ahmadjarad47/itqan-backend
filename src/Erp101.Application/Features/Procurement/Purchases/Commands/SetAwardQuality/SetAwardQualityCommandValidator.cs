using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardQuality;

internal sealed class SetAwardQualityCommandValidator : AbstractValidator<SetAwardQualityCommand>
{
    public SetAwardQualityCommandValidator()
    {
        RuleFor(c => c.Result).IsInEnum().When(c => c.Result is not null);
        RuleFor(c => c.Note).MaximumLength(PurchaseAward.NoteMaxLength);
        RuleFor(c => c.CorrectiveAction).MaximumLength(PurchaseRequest.CorrectiveActionMaxLength);
    }
}
