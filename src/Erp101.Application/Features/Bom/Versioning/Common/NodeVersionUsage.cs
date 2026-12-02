using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Common;

/// <summary>Spec 13, C3: which versions a configuration (a production model) was built from. Those are retired, never deleted.</summary>
internal static class NodeVersionUsage
{
    public static async Task<HashSet<Guid>> UsedAsync(IApplicationDbContext db, IReadOnlyCollection<Guid> versionIds, CancellationToken cancellationToken)
    {
        if (versionIds.Count == 0)
        {
            return [];
        }

        var used = await db.ProjectModels.AsNoTracking()
            .SelectMany(m => m.Items)
            .Where(i => i.VersionId != null && versionIds.Contains(i.VersionId.Value))
            .Select(i => i.VersionId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
        return [.. used];
    }
}
