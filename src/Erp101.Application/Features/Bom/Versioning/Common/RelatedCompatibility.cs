namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>Spec 13, C7/C8: the versions of the component on the other side of a relation that a new version goes with.</summary>
public sealed record RelatedCompatibility(Guid NodeId, IReadOnlyList<Guid> VersionIds);
