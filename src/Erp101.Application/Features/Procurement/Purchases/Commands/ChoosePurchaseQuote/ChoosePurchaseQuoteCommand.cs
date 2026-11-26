using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.ChoosePurchaseQuote;

/// <summary>R7: the winning quote sets the request's supplier and unit price.</summary>
public sealed record ChoosePurchaseQuoteCommand(Guid Id, Guid QuoteId, uint ExpectedVersion) : ICommand<PurchaseResponse>;
