using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>
/// One component with where it sits in the tree: <see cref="Path"/> from the root down to it (for the breadcrumb)
/// and its direct <see cref="Children"/>. <see cref="Version"/> is sent as the ETag.
/// </summary>
public sealed record BomNodeResponse(
    Guid Id,
    Guid ProjectId,
    Guid? ParentId,
    string Code,
    string Name,
    string Description,
    Discipline Discipline,
    Guid? OwnerId,
    decimal Quantity,
    UnitOfMeasure Unit,
    SourcingDecision? Decision,
    decimal? PurchaseUnitPrice,
    int Level,
    string LevelTitle,
    decimal QuantityPerEndProduct,
    IReadOnlyList<BomNodeLink> Path,
    IReadOnlyList<BomNodeChild> Children,
    DateTimeOffset CreatedAt,
    uint Version);
