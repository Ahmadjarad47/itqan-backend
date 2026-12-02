namespace Erp101.Domain.Bom;

/// <summary>
/// One cell of the compatibility matrix (spec 13): this influencer version goes with this affected version. A pair that is not
/// listed is incompatible (C9). The row has no life of its own, so it is replaced as a whole and not soft deleted.
/// </summary>
public sealed class VersionLink
{
    private VersionLink() { }

    public VersionLink(Guid influencerVersionId, Guid affectedVersionId)
    {
        InfluencerVersionId = influencerVersionId;
        AffectedVersionId = affectedVersionId;
    }

    public Guid InfluencerVersionId { get; private set; }

    public Guid AffectedVersionId { get; private set; }
}
