using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>
/// One project's variable components, their versions, the influence relations and the compatibility matrix, loaded tracked and changed
/// in memory by the handler (spec 13). <see cref="Verify"/> then checks C6 on the changed picture before anything is saved.
/// </summary>
internal sealed class ProjectVersioning
{
    private ProjectVersioning(
        Guid projectId, Dictionary<Guid, BomNode> nodes, List<NodeVersion> versions, List<NodeImpact> impacts, List<VersionLink> links)
    {
        ProjectId = projectId;
        Nodes = nodes;
        Versions = versions;
        Impacts = impacts;
        Links = links;
    }

    public Guid ProjectId { get; }

    public Dictionary<Guid, BomNode> Nodes { get; }

    public List<NodeVersion> Versions { get; }

    public List<NodeImpact> Impacts { get; }

    public List<VersionLink> Links { get; }

    public static async Task<ProjectVersioning> LoadAsync(IApplicationDbContext db, Guid projectId, CancellationToken cancellationToken)
    {
        var nodes = await db.BomNodes.Where(n => n.ProjectId == projectId).ToDictionaryAsync(n => n.Id, cancellationToken);
        var nodeIds = nodes.Keys.ToList();
        var versions = await db.NodeVersions.Where(v => nodeIds.Contains(v.NodeId)).OrderBy(v => v.Number).ToListAsync(cancellationToken);
        var impacts = await db.NodeImpacts.Where(i => i.ProjectId == projectId).ToListAsync(cancellationToken);
        var versionIds = versions.Select(v => v.Id).ToList();
        var links = await db.VersionLinks.Where(l => versionIds.Contains(l.InfluencerVersionId)).ToListAsync(cancellationToken);
        return new ProjectVersioning(projectId, nodes, versions, impacts, links);
    }

    public BomNode? Node(Guid id) => Nodes.GetValueOrDefault(id);

    public IReadOnlyList<NodeVersion> ActiveVersions(Guid nodeId) => [.. Versions.Where(v => v.NodeId == nodeId && !v.Retired)];

    public NodeVersion? Version(Guid id) => Versions.Find(v => v.Id == id);

    public string CodeOf(NodeVersion version) => NodeVersion.CodeOf(Nodes[version.NodeId].Code, version.Number);

    public IEnumerable<NodeImpact> ImpactsOf(Guid nodeId) =>
        Impacts.Where(i => i.InfluencerNodeId == nodeId || i.AffectedNodeId == nodeId);

    /// <summary>C4: whether <paramref name="from"/> drives <paramref name="to"/>, directly or through a chain of relations.</summary>
    public bool Drives(Guid from, Guid to)
    {
        var seen = new HashSet<Guid> { from };
        var queue = new Queue<Guid>([from]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in Impacts.Where(i => i.InfluencerNodeId == current).Select(i => i.AffectedNodeId))
            {
                if (next == to)
                {
                    return true;
                }

                if (seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return false;
    }

    /// <summary>The version a new row of the node gets: after the highest ever used (C1).</summary>
    public int NextNumber(Guid nodeId) => Versions.Where(v => v.NodeId == nodeId).Select(v => v.Number).DefaultIfEmpty(0).Max() + 1;

    public NodeVersion AddVersion(IApplicationDbContext db, Guid nodeId, string description, Guid? materialId)
    {
        var version = NodeVersion.Create(nodeId, NextNumber(nodeId), description, materialId);
        Versions.Add(version);
        db.NodeVersions.Add(version);
        return version;
    }

    public bool Linked(Guid influencerVersionId, Guid affectedVersionId) =>
        Links.Exists(l => l.InfluencerVersionId == influencerVersionId && l.AffectedVersionId == affectedVersionId);

    public void AddLink(IApplicationDbContext db, Guid influencerVersionId, Guid affectedVersionId)
    {
        if (Linked(influencerVersionId, affectedVersionId))
        {
            return;
        }

        var link = new VersionLink(influencerVersionId, affectedVersionId);
        Links.Add(link);
        db.VersionLinks.Add(link);
    }

    /// <summary>
    /// C7, C8: links a new (or restored) version with the versions of the components it is related to, as the caller sent them.
    /// The coverage itself is checked afterwards by <see cref="Verify"/>.
    /// </summary>
    public Result LinkNewVersion(IApplicationDbContext db, NodeVersion version, IReadOnlyList<RelatedCompatibility>? compatibility)
    {
        foreach (var impact in ImpactsOf(version.NodeId).ToList())
        {
            var isInfluencer = impact.InfluencerNodeId == version.NodeId;
            var otherId = isInfluencer ? impact.AffectedNodeId : impact.InfluencerNodeId;
            if (Node(otherId) is not { IsVariable: true })
            {
                continue;
            }

            var active = ActiveVersions(otherId).Select(v => v.Id).ToHashSet();
            foreach (var chosen in compatibility?.Where(c => c.NodeId == otherId).SelectMany(c => c.VersionIds).Distinct() ?? [])
            {
                if (!active.Contains(chosen))
                {
                    return VersioningErrors.NotLinked;
                }

                if (isInfluencer)
                {
                    AddLink(db, version.Id, chosen);
                }
                else
                {
                    AddLink(db, chosen, version.Id);
                }
            }

            impact.TouchMatrix();
        }

        return Result.Success();
    }

    /// <summary>The links between the two components of <paramref name="impact"/>, whatever the state of their versions.</summary>
    public List<VersionLink> LinksOf(NodeImpact impact)
    {
        var influencer = Versions.Where(v => v.NodeId == impact.InfluencerNodeId).Select(v => v.Id).ToHashSet();
        var affected = Versions.Where(v => v.NodeId == impact.AffectedNodeId).Select(v => v.Id).ToHashSet();
        return [.. Links.Where(l => influencer.Contains(l.InfluencerVersionId) && affected.Contains(l.AffectedVersionId))];
    }

    public void RemoveLinks(IApplicationDbContext db, IEnumerable<VersionLink> links)
    {
        foreach (var link in links.ToList())
        {
            Links.Remove(link);
            db.VersionLinks.Remove(link);
        }
    }

    /// <summary>C5: adds the pairs of a matrix. Each pair is one active version of each end of this relation, else the matrix is refused.</summary>
    public Result AddPairs(IApplicationDbContext db, NodeImpact impact, IEnumerable<VersionPair> pairs)
    {
        foreach (var pair in pairs)
        {
            var influencer = Version(pair.InfluencerVersionId);
            var affected = Version(pair.AffectedVersionId);
            if (influencer is not { Retired: false } || affected is not { Retired: false }
                || influencer.NodeId != impact.InfluencerNodeId || affected.NodeId != impact.AffectedNodeId)
            {
                return VersioningErrors.NotLinked;
            }

            AddLink(db, influencer.Id, affected.Id);
        }

        return Result.Success();
    }

    /// <summary>
    /// C6: for each relation whose two ends are both variable, every active version on each side has a partner. The failure names the
    /// versions left without one (C7, C8).
    /// </summary>
    public Result Verify(IEnumerable<NodeImpact>? only = null)
    {
        var missing = new List<string>();
        foreach (var impact in only ?? Impacts)
        {
            if (Node(impact.InfluencerNodeId) is not { IsVariable: true } || Node(impact.AffectedNodeId) is not { IsVariable: true })
            {
                continue;
            }

            var influencer = ActiveVersions(impact.InfluencerNodeId);
            var affected = ActiveVersions(impact.AffectedNodeId);
            var (noInfluencer, noAffected) = CompatibilityCoverage.Uncovered(
                [.. influencer.Select(v => v.Id)],
                [.. affected.Select(v => v.Id)],
                Links.Select(l => (l.InfluencerVersionId, l.AffectedVersionId)));
            missing.AddRange(noInfluencer.Concat(noAffected).Select(id => CodeOf(Version(id)!)));
        }

        return missing.Count == 0 ? Result.Success() : VersioningErrors.Incomplete(missing.Distinct());
    }
}
