using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.CancelProductionOrder;

/// <summary>Spec 13, C26: cancels the order and gives the rest of its holds back to the free stock. Units it already made stay (projects.manage).</summary>
public sealed record CancelProductionOrderCommand(Guid Id, uint ExpectedVersion) : ICommand<ProductionOrderResponse>;
