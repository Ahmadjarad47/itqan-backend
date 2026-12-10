using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetProjectItems;

/// <summary>One row of the flat items table of a project (spec 13): the component, how it is classified, its versions and relations.</summary>
public sealed record ProjectItemResponse(
    Guid NodeId,
    string Code,
    string Name,
    int Level,
    NodeVariability? Variability,
    InfluenceRole? InfluenceRole,
    IReadOnlyList<VariabilityCriterion> Criteria,
    IReadOnlyList<string> Versions,
    string? CurrentVersion,
    int ImpactCount,
    uint Version);
