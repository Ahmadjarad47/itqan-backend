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
        var code = await db.BomNodes.AsNoTracking().Where(n => n.Id == query.NodeId).Select(n => n.Code).SingleOrDefaultAsync(cancellationToken);
        if (code is null)
        {
            return BomNodeErrors.NotFound;
        }

        var versions = await db.NodeVersions.AsNoTracking().Where(v => v.NodeId == query.NodeId).OrderBy(v => v.Number).ToListAsync(cancellationToken);
        var used = await NodeVersionUsage.UsedAsync(db, [.. versions.Select(v => v.Id)], cancellationToken);
        IReadOnlyList<NodeVersionResponse> list = [.. versions.Select(v => v.ToResponse(code, used.Contains(v.Id)))];
        return Result.Success(list);
    }
}
