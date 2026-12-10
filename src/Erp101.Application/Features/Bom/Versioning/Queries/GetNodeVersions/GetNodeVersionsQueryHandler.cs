using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetNodeVersions;

internal sealed class GetNodeVersionsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetNodeVersionsQuery, IReadOnlyList<NodeVersionResponse>>
{
    public async ValueTask<Result<IReadOnlyList<NodeVersionResponse>>> Handle(GetNodeVersionsQuery query, CancellationToken cancellationToken)
    {
        var node = await db.BomNodes.AsNoTracking().Where(n => n.Id == query.NodeId).Select(n => new { n.Code, n.CurrentVersionId }).SingleOrDefaultAsync(cancellationToken);
        if (node is null)
        {
            return BomNodeErrors.NotFound;
        }

        var versions = await db.NodeVersions.AsNoTracking().Where(v => v.NodeId == query.NodeId).OrderBy(v => v.Number).ToListAsync(cancellationToken);
        var used = await NodeVersionUsage.UsedAsync(db, [.. versions.Select(v => v.Id)], cancellationToken);
        IReadOnlyList<NodeVersionResponse> list = [.. versions.Select(v => v.ToResponse(node.Code, used.Contains(v.Id), node.CurrentVersionId == v.Id))];
        return Result.Success(list);
    }
}
