namespace Erp101.Domain.Bom;

/// <summary>Where one variable component stands while a configuration is being chosen (spec 13, C10 to C12).</summary>
public enum ResolutionStatus
{
    /// <summary>One version is chosen, by the system (C11) or by the user, and it fits the influencers.</summary>
    Selected = 0,

    /// <summary>Several versions fit: the user picks.</summary>
    Choose = 1,

    /// <summary>No version fits the influencers' choices (C11): see <see cref="ResolvedComponent.Blockers"/>.</summary>
    Conflict = 2,

    /// <summary>An influencer is not chosen yet.</summary>
    Waiting = 3,

    /// <summary>The version sent for it does not fit (C12).</summary>
    Invalid = 4,
}

/// <summary>One variable component in a resolution. <see cref="Available"/> is what fits the chosen influencers (C10).</summary>
public sealed record ResolvedComponent(
    Guid NodeId,
    ResolutionStatus Status,
    IReadOnlyList<Guid> Available,
    Guid? Selected,
    bool Automatic,
    IReadOnlyList<Guid> Blockers);

public sealed record ConfigurationResolution(IReadOnlyList<ResolvedComponent> Components)
{
    public bool Complete => Components.All(c => c.Status == ResolutionStatus.Selected);

    /// <summary>The chosen version per component, for the components that have one.</summary>
    public IReadOnlyDictionary<Guid, Guid> Selections =>
        Components.Where(c => c.Status == ResolutionStatus.Selected).ToDictionary(c => c.NodeId, c => c.Selected!.Value);
}

/// <summary>
/// Spec 13, C10 to C12: from the user's choices of versions, what each variable component can be, what the system picks by itself and what
/// clashes. A pure function of the data, so the preview and the final check give the same answer.
/// </summary>
public static class ConfigurationResolver
{
    /// <param name="nodes">The project's components. Only the variable ones with an active version take part.</param>
    /// <param name="versions">Every version of those components.</param>
    /// <param name="impacts">The relations (influencer to affected).</param>
    /// <param name="links">The compatibility pairs (influencer version, affected version).</param>
    /// <param name="selections">Component to chosen version, as sent. May be partial.</param>
    public static ConfigurationResolution Resolve(
        IReadOnlyCollection<BomNode> nodes,
        IReadOnlyCollection<NodeVersion> versions,
        IReadOnlyCollection<NodeImpact> impacts,
        IReadOnlyCollection<(Guid Influencer, Guid Affected)> links,
        IReadOnlyDictionary<Guid, Guid> selections)
    {
        var active = versions.Where(v => !v.Retired).ToLookup(v => v.NodeId, v => v.Id);
        var variable = nodes.Where(n => n.IsVariable && active[n.Id].Any()).OrderBy(n => n.Code, StringComparer.Ordinal).ToList();
        var variableIds = variable.Select(n => n.Id).ToHashSet();
        var done = new Dictionary<Guid, ResolvedComponent>();
        var visiting = new HashSet<Guid>();

        // A component that is both influencer and affected (C4) sits in the middle of a chain: it waits for its own influencers and then
        // drives the next ones. Relations never form a loop (NodeImpact.Cycle); should one slip in, the loop just waits instead of recursing.
        ResolvedComponent Of(Guid nodeId)
        {
            if (done.TryGetValue(nodeId, out var known))
            {
                return known;
            }

            if (!visiting.Add(nodeId))
            {
                return new ResolvedComponent(nodeId, ResolutionStatus.Waiting, [], null, false, []);
            }

            var own = active[nodeId].ToList();
            var allowed = own.ToHashSet();
            var pending = false;
            var blockers = new List<Guid>();
            foreach (var influencer in impacts.Where(i => i.AffectedNodeId == nodeId && variableIds.Contains(i.InfluencerNodeId)).Select(i => i.InfluencerNodeId))
            {
                var resolved = Of(influencer);
                if (resolved.Status != ResolutionStatus.Selected)
                {
                    pending = true;
                    continue;
                }

                blockers.Add(influencer);
                var chosen = resolved.Selected!.Value;
                allowed.IntersectWith(links.Where(l => l.Influencer == chosen).Select(l => l.Affected));
            }

            var available = own.Where(allowed.Contains).ToList();
            ResolvedComponent result;
            if (pending)
            {
                result = new ResolvedComponent(nodeId, ResolutionStatus.Waiting, [], null, false, []);
            }
            else if (selections.TryGetValue(nodeId, out var sent))
            {
                result = available.Contains(sent)
                    ? new ResolvedComponent(nodeId, ResolutionStatus.Selected, available, sent, false, blockers)
                    : new ResolvedComponent(nodeId, ResolutionStatus.Invalid, available, sent, false, blockers);
            }
            else if (available.Count == 1)
            {
                result = new ResolvedComponent(nodeId, ResolutionStatus.Selected, available, available[0], true, blockers);
            }
            else if (available.Count > 1)
            {
                result = new ResolvedComponent(nodeId, ResolutionStatus.Choose, available, null, false, blockers);
            }
            else
            {
                result = new ResolvedComponent(nodeId, ResolutionStatus.Conflict, [], null, false, blockers);
            }

            done[nodeId] = result;
            return result;
        }

        return new ConfigurationResolution([.. variable.Select(n => Of(n.Id))]);
    }
}
