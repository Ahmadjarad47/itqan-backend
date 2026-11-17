using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>The project's product tree root (level 0), created with the project (spec 03, B1).</summary>
internal static class ProjectRoots
{
    public static async Task<Guid?> IdAsync(IApplicationDbContext db, Guid projectId, CancellationToken cancellationToken) =>
        await db.BomNodes
            .Where(n => n.ProjectId == projectId && n.ParentId == null)
            .Select(n => (Guid?)n.Id)
            .SingleOrDefaultAsync(cancellationToken);
}
