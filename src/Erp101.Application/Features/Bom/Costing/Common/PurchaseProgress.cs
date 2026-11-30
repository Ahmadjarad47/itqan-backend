using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Costing.Common;

/// <summary>How far the purchase of each bought component is, 0–100, for the components of the given projects.</summary>
internal static class PurchaseProgress
{
    public static async Task<Dictionary<Guid, decimal>> ByNodeAsync(
        IApplicationDbContext db, IReadOnlyCollection<Guid> projectIds, CancellationToken cancellationToken) =>
        (await db.PurchaseRequests.AsNoTracking()
            .Where(p => p.NodeId != null && p.ProjectId != null && projectIds.Contains(p.ProjectId.Value))
            .Select(p => new { NodeId = p.NodeId!.Value, Done = p.Stages.Count(s => s.Done) })
            .ToListAsync(cancellationToken))
        .GroupBy(p => p.NodeId)
        .ToDictionary(g => g.Key, g => g.Last().Done * 100m / PurchaseRequest.StageCount);
}
