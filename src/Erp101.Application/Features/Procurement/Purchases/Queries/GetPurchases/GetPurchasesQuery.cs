using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

/// <summary>
/// Newest number first. <paramref name="Search"/> matches the number or title; <paramref name="Stage"/> is the stage the request is
/// currently waiting on; <paramref name="State"/> is one of <see cref="PurchaseState"/>.
/// </summary>
public sealed record GetPurchasesQuery(
    string? Search,
    PurchaseKind? Kind,
    Guid? ProjectId,
    Guid? SupplierId,
    PurchasePriority? Priority,
    PurchaseStageKey? Stage,
    PurchaseState? State,
    PageRequest Page) : IQuery<PagedList<PurchaseListItem>>;
