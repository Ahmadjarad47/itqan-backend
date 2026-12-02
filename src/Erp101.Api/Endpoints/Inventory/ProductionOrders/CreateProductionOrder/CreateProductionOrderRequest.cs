using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.CreateProductionOrder;

public sealed record CreateProductionOrderRequest(
    IReadOnlyList<ConfigurationSelection>? Selections, int Quantity, string? Name, string? ContractRef, DateOnly ContractDate);
