using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Common;

/// <summary>
/// One variable component in a preview (spec 13, C10 to C12): what it can be, what is chosen and why. <see cref="Blockers"/> are the
/// influencers whose choice narrowed it (the reason of a conflict); <see cref="SuggestedVersionId"/> is the newest fitting version (C11).
/// </summary>
public sealed record ResolvedComponentResponse(
    Guid NodeId,
    string Code,
    string Name,
    InfluenceRole? InfluenceRole,
    ResolutionStatus Status,
    IReadOnlyList<ConfigurationVersionOption> Versions,
    Guid? SelectedVersionId,
    bool Automatic,
    Guid? SuggestedVersionId,
    IReadOnlyList<ImpactNodeRef> Blockers);
