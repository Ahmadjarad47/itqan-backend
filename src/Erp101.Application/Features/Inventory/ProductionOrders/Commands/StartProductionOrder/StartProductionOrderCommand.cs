using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.StartProductionOrder;

/// <summary>
/// Spec 13, C25: moves a reserved order to production, once, and makes its serial units (projects.manage). With a shortage on the
/// reservations it needs <see cref="AcknowledgeShortage"/> (C20).
/// </summary>
public sealed record StartProductionOrderCommand(Guid Id, bool AcknowledgeShortage, uint ExpectedVersion) : ICommand<ProductionOrderResponse>;
