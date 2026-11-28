using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasesFull;

/// <summary>
/// <c>GET purchases?view=full</c>: the same filters, order and paging as the list; each item is what <c>GET purchases/{id}</c> returns
/// (stages, contacts, quotes, MCDM and version).
/// </summary>
public sealed record GetPurchasesFullQuery(GetPurchasesQuery Filter) : IQuery<PagedList<PurchaseResponse>>;
