using Erp101.Application.Features.Procurement.Purchases.Common;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseQuote;

internal sealed class UpdatePurchaseQuoteCommandValidator : AbstractValidator<UpdatePurchaseQuoteCommand>
{
    public UpdatePurchaseQuoteCommandValidator() => RuleFor(c => c.Quote).ValidQuote();
}
