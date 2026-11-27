using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Files;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Common;

/// <summary>What the product tree's decisions and deletions do to purchase requests (spec 06, R2 and R12). Nothing is saved here.</summary>
internal static class ComponentPurchases
{
    /// <summary>
    /// R2: deciding <b>buy</b> opens the component's request (title = its name, quantity = the lot size, unit = its unit) unless it has
    /// one. Deciding <b>make</b> or undeciding removes the request when no stage is done and keeps it otherwise. Returns the request's id
    /// while the component has one.
    /// </summary>
    public static async Task<Guid?> SyncAsync(
        IApplicationDbContext db, BomNode node, BomTree tree, SourcingDecision? decision, TimeProvider time, CancellationToken cancellationToken)
    {
        var existing = await db.PurchaseRequests.Include(p => p.Stages).SingleOrDefaultAsync(p => p.NodeId == node.Id, cancellationToken);
        if (decision == SourcingDecision.Buy)
        {
            if (existing is not null)
            {
                return existing.Id;
            }

            var productionQuantity = await db.Projects.Where(p => p.Id == node.ProjectId).Select(p => p.ProductionQuantity).SingleAsync(cancellationToken);
            var lotSize = productionQuantity * tree.QuantityPerEndProduct(node.Id);
            var year = time.GetUtcNow().UtcDateTime.Year;
            var number = await PurchaseChecks.NextNumberAsync(db, year, cancellationToken);
            var opened = PurchaseRequest.Open(
                number, node.ProjectId, node.Id, null, new PurchaseData(node.Name, lotSize, node.Unit, PurchasePriority.Normal, null, null, null));
            db.PurchaseRequests.Add(opened);
            return opened.Id;
        }

        if (existing is null)
        {
            return null;
        }

        if (existing.EnsureDeletable().IsSuccess)
        {
            await TaskCleanup.RemoveForAsync(db, [], projectId: null, [], [existing.Id], cancellationToken); // spec 07, T11
            await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.Purchase, [existing.Id], cancellationToken); // spec 09, A4
            db.PurchaseRequests.Remove(existing);
            return null;
        }

        return existing.Id;
    }

    /// <summary>
    /// R12: components or a project are being deleted. Their requests that have not started go; started ones stay, unlinked from them.
    /// </summary>
    public static async Task RemoveForAsync(
        IApplicationDbContext db, IReadOnlyCollection<Guid> nodeIds, Guid? projectId, CancellationToken cancellationToken)
    {
        var requests = await db.PurchaseRequests
            .Include(p => p.Stages)
            .Where(p => (p.NodeId != null && nodeIds.Contains(p.NodeId.Value)) || (projectId != null && p.ProjectId == projectId))
            .ToListAsync(cancellationToken);
        foreach (var request in requests)
        {
            if (request.EnsureDeletable().IsSuccess)
            {
                await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.Purchase, [request.Id], cancellationToken); // spec 09, A4
                db.PurchaseRequests.Remove(request);
            }
            else
            {
                request.Unlink();
            }
        }
    }
}
