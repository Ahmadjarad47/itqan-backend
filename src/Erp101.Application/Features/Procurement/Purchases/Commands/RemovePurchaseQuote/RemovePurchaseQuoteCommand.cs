using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.RemovePurchaseQuote;

/// <summary>R7: removing the chosen quote clears the request's supplier and price. Refused while the stage that relies on it is done.</summary>
public sealed record RemovePurchaseQuoteCommand(Guid Id, Guid QuoteId, uint ExpectedVersion) : ICommand<PurchaseResponse>;
