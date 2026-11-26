using Erp101.Application.Features.Procurement.Purchases.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseContact;

internal sealed class AddPurchaseContactCommandValidator : AbstractValidator<AddPurchaseContactCommand>
{
    public AddPurchaseContactCommandValidator()
    {
        RuleFor(c => c.SupplierId).NotEmpty();
        RuleFor(c => c.Channel).IsInEnum();
        RuleFor(c => c.ExpectedReplyDate).GreaterThanOrEqualTo(c => c.ContactedAt).When(c => c.ExpectedReplyDate is not null)
            .WithMessage("موعد الرد المتوقع قبل تاريخ التواصل.");
        RuleFor(c => c.Note).ContactNote();
    }
}
