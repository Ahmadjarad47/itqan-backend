using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Commands.AddPurchaseQuote;

/// <summary>R6: the supplier's contacts in this request are marked replied.</summary>
public sealed record AddPurchaseQuoteCommand(Guid Id, Guid SupplierId, PurchaseQuoteInput Quote, uint ExpectedVersion) : ICommand<PurchaseResponse>;
