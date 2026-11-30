using Erp101.Domain.Procurement;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.SetAwardArrival;

internal sealed class SetAwardArrivalCommandValidator : AbstractValidator<SetAwardArrivalCommand>
{
    public SetAwardArrivalCommandValidator()
    {
        RuleFor(c => c.Note).MaximumLength(PurchaseAward.NoteMaxLength);
    }
}
