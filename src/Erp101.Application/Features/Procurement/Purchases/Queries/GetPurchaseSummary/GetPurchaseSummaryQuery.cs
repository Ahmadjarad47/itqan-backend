using Erp101.Application.Abstractions.Messaging;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseSummary;

public sealed record GetPurchaseSummaryQuery : IQuery<PurchaseSummaryResponse>;
