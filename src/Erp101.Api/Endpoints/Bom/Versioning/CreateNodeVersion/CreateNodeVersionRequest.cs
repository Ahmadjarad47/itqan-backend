using Erp101.Application.Features.Bom.Versioning.Common;

namespace Erp101.Api.Endpoints.Bom.Versioning.CreateNodeVersion;

public sealed record CreateNodeVersionRequest(string? Description, Guid? MaterialId, IReadOnlyList<RelatedCompatibility>? Compatibility);
