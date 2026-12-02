namespace Erp101.Domain.Bom;

/// <summary>Spec 13, C6: when both ends of a relation are variable, every active version on each side needs at least one partner on the other.</summary>
public static class CompatibilityCoverage
{
    /// <summary>
    /// The active versions that have no partner in <paramref name="links"/>: first the influencer's, then the affected's.
    /// Links that point at a version outside the two lists (retired, deleted) do not count.
    /// </summary>
    public static (IReadOnlyList<Guid> Influencer, IReadOnlyList<Guid> Affected) Uncovered(
        IReadOnlyCollection<Guid> influencerVersions,
        IReadOnlyCollection<Guid> affectedVersions,
        IEnumerable<(Guid Influencer, Guid Affected)> links)
    {
        var influencerSet = influencerVersions.ToHashSet();
        var affectedSet = affectedVersions.ToHashSet();
        var valid = links.Where(l => influencerSet.Contains(l.Influencer) && affectedSet.Contains(l.Affected)).ToList();
        var coveredInfluencers = valid.Select(l => l.Influencer).ToHashSet();
        var coveredAffected = valid.Select(l => l.Affected).ToHashSet();
        return (
            influencerVersions.Where(v => !coveredInfluencers.Contains(v)).ToList(),
            affectedVersions.Where(v => !coveredAffected.Contains(v)).ToList());
    }
}
