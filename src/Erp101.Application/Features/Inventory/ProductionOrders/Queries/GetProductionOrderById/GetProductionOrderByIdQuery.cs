using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.GetProductionOrderById;

/// <summary>One order with its reservations (projects.view). The version is the ETag for reserve, start, cancel and release.</summary>
public sealed record GetProductionOrderByIdQuery(Guid Id) : IQuery<ProductionOrderResponse>;
