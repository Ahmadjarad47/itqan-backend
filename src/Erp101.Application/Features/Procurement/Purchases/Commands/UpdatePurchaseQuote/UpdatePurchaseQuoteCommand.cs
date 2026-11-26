using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.UpdatePurchaseQuote;

/// <summary>R7: editing the chosen quote's price updates the request's price. The quote's supplier never changes.</summary>
public sealed record UpdatePurchaseQuoteCommand(Guid Id, Guid QuoteId, PurchaseQuoteInput Quote, uint ExpectedVersion) : ICommand<PurchaseResponse>;
