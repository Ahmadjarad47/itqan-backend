using Erp101.Domain.Common;

namespace Erp101.Domain.Bom;

/// <summary>
/// "The influencer drives the affected" (spec 13, C4): both are components of the same project. Which versions go together is the
/// <see cref="VersionLink"/> matrix of this relation.
/// </summary>
public sealed class NodeImpact : AuditableEntity
{
    public const int DescriptionMaxLength = 500;

    private NodeImpact() { }

    private NodeImpact(Guid id) : base(id) { }

    public Guid ProjectId { get; private set; }

    public Guid InfluencerNodeId { get; private set; }

    public Guid AffectedNodeId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    /// <summary>Bumped when the matrix of this relation changes, so the relation's version (ETag) covers its matrix.</summary>
    public int MatrixRevision { get; private set; }

    public void TouchMatrix() => MatrixRevision++;

    public static NodeImpact Create(Guid projectId, Guid influencerNodeId, Guid affectedNodeId, string description, Guid? id = null)
    {
        var impact = id is { } fixedId ? new NodeImpact(fixedId) : new NodeImpact();
        impact.ProjectId = projectId;
        impact.InfluencerNodeId = influencerNodeId;
        impact.AffectedNodeId = affectedNodeId;
        impact.Update(description);
        return impact;
    }

    public void Update(string description) => Description = description.Trim();
}
