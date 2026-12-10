using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetProjectTree;

/// <summary>One component of the flat tree.</summary>
public sealed record ProjectTreeNode(
    Guid Id,
    Guid? ParentId,
    string Code,
    string Name,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit,
    SourcingDecision? Decision,
    decimal? PurchaseUnitPrice,
    Guid? ImageId,
    int Level,
    int ChildCount,
    decimal QuantityPerEndProduct,
    uint Version,
    string? OwnerName,
    NodeVariability? Variability = null,
    int ActiveVersionCount = 0,
    string? CurrentVersionCode = null);
