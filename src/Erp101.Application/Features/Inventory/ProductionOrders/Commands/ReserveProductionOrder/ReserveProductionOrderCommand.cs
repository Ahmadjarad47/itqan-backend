using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.ReserveProductionOrder;

/// <summary>Spec 13, C22: completes the missing part of an order's reservations from the free stock, by hand, after goods arrive (projects.manage).</summary>
public sealed record ReserveProductionOrderCommand(Guid Id, uint ExpectedVersion) : ICommand<ProductionOrderResponse>;
