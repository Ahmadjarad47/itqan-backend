namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>One cell of a compatibility matrix: these two versions go together (spec 13).</summary>
public sealed record VersionPair(Guid InfluencerVersionId, Guid AffectedVersionId);
