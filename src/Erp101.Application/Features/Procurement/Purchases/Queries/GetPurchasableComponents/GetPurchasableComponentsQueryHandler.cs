using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasableComponents;

internal sealed class GetPurchasableComponentsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetPurchasableComponentsQuery, IReadOnlyList<PurchasableComponent>>
{
    public async ValueTask<Result<IReadOnlyList<PurchasableComponent>>> Handle(GetPurchasableComponentsQuery query, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking()
            .Where(p => p.Id == query.ProjectId)
            .Select(p => new { p.Name, p.ProductionQuantity })
            .SingleOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        var nodes = await db.BomNodes.AsNoTracking().Where(n => n.ProjectId == query.ProjectId).ToListAsync(cancellationToken);
        var tree = new BomTree(nodes);
        var bought = nodes.Where(n => !n.IsRoot && n.Decision == SourcingDecision.Buy).OrderBy(n => n.Code, StringComparer.Ordinal).ToList();
        var ids = bought.Select(n => n.Id).ToList();
        var requests = await db.PurchaseRequests.AsNoTracking()
            .Where(p => p.NodeId != null && ids.Contains(p.NodeId.Value))
            .ToDictionaryAsync(p => p.NodeId!.Value, p => p.Id, cancellationToken);
        var files = await db.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == AttachmentOwnerType.BomNode && ids.Contains(a.OwnerId) && a.Kind != AttachmentKind.Image)
            .GroupBy(a => a.OwnerId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        return bought
            .Select(n => new PurchasableComponent(
                n.Id, n.Code, n.Name, project.Name, project.ProductionQuantity * tree.QuantityPerEndProduct(n.Id), n.Unit,
                files.GetValueOrDefault(n.Id), requests.TryGetValue(n.Id, out var request) ? request : null))
            .ToList();
    }
}
