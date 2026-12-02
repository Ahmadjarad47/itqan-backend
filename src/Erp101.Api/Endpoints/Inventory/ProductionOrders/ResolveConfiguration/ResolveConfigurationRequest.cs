using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Api.Endpoints.Inventory.ProductionOrders.ResolveConfiguration;

public sealed record ResolveConfigurationRequest(IReadOnlyList<ConfigurationSelection>? Selections, int? Quantity);
