using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Procurement;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;

/// <summary>
/// Newest number first. <paramref name="Search"/> matches the number or title; <paramref name="Stage"/> is the stage the request is
/// currently waiting on; <paramref name="State"/> is one of <see cref="PurchaseState"/>. <paramref name="SupplierId"/> is the
/// chosen supplier; <paramref name="Involving"/> also finds one that only quoted. <paramref name="WithoutProject"/> keeps the
/// requests that belong to no project.
/// </summary>
public sealed record GetPurchasesQuery(
    string? Search,
    PurchaseKind? Kind,
    Guid? ProjectId,
    Guid? SupplierId,
    PurchasePriority? Priority,
    PurchaseStageKey? Stage,
    PurchaseState? State,
    PageRequest Page,
    Guid? Involving = null,
    bool WithoutProject = false,
    Guid? NodeId = null) : IQuery<PagedList<PurchaseListItem>>;
