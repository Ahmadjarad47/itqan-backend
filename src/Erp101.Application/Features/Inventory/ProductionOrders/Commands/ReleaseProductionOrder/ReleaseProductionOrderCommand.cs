using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Commands.ReleaseProductionOrder;

/// <summary>Spec 13, C26: gives back what an order still holds once its issues are done; the order stays as it is (projects.manage).</summary>
public sealed record ReleaseProductionOrderCommand(Guid Id, uint ExpectedVersion) : ICommand<ProductionOrderResponse>;
