using Erp101.Domain.Bom;

namespace Erp101.Application.Features.Bom.Versioning.Common;

internal static class VersioningMapping
{
    public static NodeVersionResponse ToResponse(this NodeVersion version, string nodeCode, bool used, bool current = false) => new(
        version.Id, version.NodeId, version.Number, NodeVersion.CodeOf(nodeCode, version.Number), version.Description,
        version.MaterialId, version.Retired, used, version.Version, current);
}
