using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;

namespace Erp101.Api.Endpoints.Bom.Versioning.SetNodeClassification;

/// <summary><see cref="Variability"/> and <see cref="InfluenceRole"/> null mean not classified.</summary>
public sealed record SetNodeClassificationRequest(
    NodeVariability? Variability,
    IReadOnlyList<VariabilityCriterion>? Criteria,
    string? Note,
    InfluenceRole? InfluenceRole,
    IReadOnlyList<RelatedCompatibility>? Compatibility);
