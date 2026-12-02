using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Common;

internal static class VersionLoader
{
    /// <summary>The project of a version's component, or null when the version does not exist.</summary>
    public static async Task<Guid?> ProjectOfAsync(IApplicationDbContext db, Guid versionId, CancellationToken cancellationToken) =>
        await db.NodeVersions.Where(v => v.Id == versionId)
            .Join(db.BomNodes, v => v.NodeId, n => n.Id, (v, n) => (Guid?)n.ProjectId)
            .SingleOrDefaultAsync(cancellationToken);
}
