using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>One component of the tree as it is frozen into a model (spec 13, C13).</summary>
internal sealed record FrozenNode(
    Guid NodeId, Guid? ParentNodeId, string ParentCode, string Code, string Name, decimal Quantity, UnitOfMeasure Unit, Guid? VersionId, int? VersionNumber);
