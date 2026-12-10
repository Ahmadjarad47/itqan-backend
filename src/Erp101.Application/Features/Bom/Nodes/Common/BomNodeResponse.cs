using System.Text.Json;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Nodes.Common;

/// <summary>
/// One component with where it sits in the tree: <see cref="Path"/> from the root down to it (for the breadcrumb),
/// its direct <see cref="Children"/> and the raw <see cref="Materials"/> it uses (spec 05b). <see cref="Version"/> is sent as the ETag.
/// <see cref="ImageId"/> is the component's picture (spec 10; served by <c>GET nodes/{id}/image</c>).
/// <see cref="CurrentVersionId"/>, <see cref="CurrentVersionCode"/> and <see cref="ActiveVersionCount"/> are the component's versions (spec 19, K1).
/// <see cref="PurchaseId"/> is only filled by the sourcing decision: the component's purchase request (spec 06, R2).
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
    Guid? ImageId,
    int Level,
    string LevelTitle,
    decimal QuantityPerEndProduct,
    IReadOnlyList<BomNodeLink> Path,
    IReadOnlyList<BomNodeChild> Children,
    IReadOnlyList<NodeMaterialResponse> Materials,
    DateTimeOffset CreatedAt,
    uint Version,
    Guid? PurchaseId = null,
    IReadOnlyDictionary<string, JsonElement>? CustomFields = null,
    string? OwnerName = null,
    NodeVariability? Variability = null,
    IReadOnlyList<VariabilityCriterion>? Criteria = null,
    string? VariabilityNote = null,
    InfluenceRole? InfluenceRole = null,
    Guid? CurrentVersionId = null,
    string? CurrentVersionCode = null,
    int ActiveVersionCount = 0);
