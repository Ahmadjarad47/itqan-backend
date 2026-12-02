using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.ResolveConfiguration;

/// <summary>
/// Spec 13, C10 to C12: from the versions chosen so far, what every variable component can be, what the system picks, what clashes, and
/// (when complete) what the configuration needs from stock and what is short. Saves nothing (projects.view).
/// </summary>
public sealed record ResolveConfigurationQuery(Guid ProjectId, IReadOnlyList<ConfigurationSelection> Selections, int Quantity)
    : IQuery<ConfigurationPreviewResponse>;
