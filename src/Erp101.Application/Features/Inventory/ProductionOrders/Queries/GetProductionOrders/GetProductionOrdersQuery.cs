using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Inventory;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrders;

/// <summary>Production orders, newest first, one page (projects.view). <paramref name="Search"/> matches the number, contract or project code.</summary>
public sealed record GetProductionOrdersQuery(Guid? ProjectId, ProductionOrderStatus? Status, string? Search, PageRequest Page)
    : IQuery<PagedList<ProductionOrderListItem>>;
