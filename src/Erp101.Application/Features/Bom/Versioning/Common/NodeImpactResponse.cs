namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>
/// "The influencer drives the affected" with its whole compatibility matrix in <see cref="Pairs"/> (spec 13). <see cref="Version"/> is the ETag
/// of the relation and of its matrix.
/// </summary>
public sealed record NodeImpactResponse(
    Guid Id,
    Guid ProjectId,
    ImpactNodeRef Influencer,
    ImpactNodeRef Affected,
    string Description,
    IReadOnlyList<VersionPair> Pairs,
    uint Version);
