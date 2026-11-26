using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetPurchaseStage;

internal sealed class SetPurchaseStageCommandValidator : AbstractValidator<SetPurchaseStageCommand>
{
    public SetPurchaseStageCommandValidator()
    {
        RuleFor(c => c.Key).IsInEnum();
        RuleFor(c => c.Note).MaximumLength(PurchaseStage.NoteMaxLength);
    }
}
