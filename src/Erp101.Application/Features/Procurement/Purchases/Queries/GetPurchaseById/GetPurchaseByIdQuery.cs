using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Common;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchaseById;

/// <summary>The request with its stages, contacts, quotes, MCDM matrix and every computed value.</summary>
public sealed record GetPurchaseByIdQuery(Guid Id) : IQuery<PurchaseResponse>;
