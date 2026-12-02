using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Application.Features.Bom.Versioning.Commands.CreateNodeImpact;

/// <summary>
/// Spec 13, C4 and C8: "the influencer drives the affected" (bom.edit). When both are variable, <see cref="Pairs"/> is their
/// compatibility matrix and it must cover every active version of both.
/// </summary>
public sealed record CreateNodeImpactCommand(
    Guid ProjectId, Guid InfluencerNodeId, Guid AffectedNodeId, string Description, IReadOnlyList<VersionPair>? Pairs)
    : ICommand<NodeImpactResponse>;
