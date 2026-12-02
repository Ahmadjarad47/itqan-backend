using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Api.Endpoints.Bom.Versioning.SetImpactCompatibility;

public sealed record SetImpactCompatibilityRequest(IReadOnlyList<VersionPair>? Pairs);
