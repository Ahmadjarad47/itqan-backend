using Erp101.Application.Features.Procurement.Purchases.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseQuote;

internal sealed class AddPurchaseQuoteCommandValidator : AbstractValidator<AddPurchaseQuoteCommand>
{
    public AddPurchaseQuoteCommandValidator()
    {
        RuleFor(c => c.SupplierId).NotEmpty();
        RuleFor(c => c.Quote).ValidQuote();
    }
}
