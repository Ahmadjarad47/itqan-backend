using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Queries.GetProjectTree;

internal sealed class GetProjectTreeQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProjectTreeQuery, ProjectTreeResponse>
{
    public async ValueTask<Result<ProjectTreeResponse>> Handle(GetProjectTreeQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == query.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var tree = new BomTree(await db.BomNodes.AsNoTracking().Where(n => n.ProjectId == query.ProjectId).ToListAsync(cancellationToken));
        if (tree.Root is not { } root)
        {
            return BomNodeErrors.NotFound; // every project has a root (B1); kept as a guard
        }

        var owners = await BomNodeOwners.NamesAsync(db, tree.Nodes, cancellationToken);
        var nodes = tree.Flatten()
            .Select(item => new ProjectTreeNode(
                item.Node.Id,
                item.Node.ParentId,
                item.Node.Code,
                item.Node.Name,
                item.Node.Discipline,
                item.Node.OwnerId,
                item.Node.Quantity,
                item.Node.Unit,
                item.Node.Decision,
                item.Node.PurchaseUnitPrice,
                item.Node.ImageId,
                item.Level,
                tree.Children(item.Node.Id).Count,
                tree.QuantityPerEndProduct(item.Node.Id),
                item.Node.Version,
                item.Node.OwnerId is { } owner ? owners.GetValueOrDefault(owner) : null))
            .ToList();

        return new ProjectTreeResponse(query.ProjectId, root.Id, tree.Depth() + 1, nodes.Count, nodes);
    }
}
