using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Versioning.Commands.SetNodeClassification;

/// <summary>
/// Spec 13: fixed or variable, why, and the role (bom.edit). A component that becomes variable gets <c>v1</c> (C1); if it is already
/// related to variable components, <see cref="Compatibility"/> says which of their versions v1 goes with (C8).
/// </summary>
public sealed record SetNodeClassificationCommand(
    Guid Id,
    NodeVariability? Variability,
    IReadOnlyList<VariabilityCriterion> Criteria,
    string Note,
    InfluenceRole? InfluenceRole,
    IReadOnlyList<RelatedCompatibility>? Compatibility,
    uint ExpectedVersion) : ICommand<BomNodeResponse>;
