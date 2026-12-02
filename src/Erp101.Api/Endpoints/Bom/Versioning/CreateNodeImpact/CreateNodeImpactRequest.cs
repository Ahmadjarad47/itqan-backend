using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Api.Endpoints.Bom.Versioning.CreateNodeImpact;

public sealed record CreateNodeImpactRequest(Guid InfluencerNodeId, Guid AffectedNodeId, string? Description, IReadOnlyList<VersionPair>? Pairs);
