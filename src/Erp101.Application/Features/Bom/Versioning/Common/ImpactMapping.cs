using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Versioning.Common;

internal static class ImpactMapping
{
    public static NodeImpactResponse ToResponse(this NodeImpact impact, ProjectVersioning versioning)
    {
        var active = versioning.Versions.Where(v => !v.Retired).Select(v => v.Id).ToHashSet();
        var influencerIds = versioning.Versions.Where(v => v.NodeId == impact.InfluencerNodeId).Select(v => v.Id).ToHashSet();
        var affectedIds = versioning.Versions.Where(v => v.NodeId == impact.AffectedNodeId).Select(v => v.Id).ToHashSet();
        return new NodeImpactResponse(
            impact.Id,
            impact.ProjectId,
            Ref(versioning.Nodes[impact.InfluencerNodeId]),
            Ref(versioning.Nodes[impact.AffectedNodeId]),
            impact.Description,
            [.. versioning.Links
                .Where(l => influencerIds.Contains(l.InfluencerVersionId) && affectedIds.Contains(l.AffectedVersionId) && active.Contains(l.InfluencerVersionId) && active.Contains(l.AffectedVersionId))
                .Select(l => new VersionPair(l.InfluencerVersionId, l.AffectedVersionId))],
            impact.Version);
    }

    private static ImpactNodeRef Ref(BomNode node) => new(node.Id, node.Code, node.Name, node.Variability);
}
