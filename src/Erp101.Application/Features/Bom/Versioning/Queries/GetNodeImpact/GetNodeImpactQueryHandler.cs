using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetNodeImpact;

internal sealed class GetNodeImpactQueryHandler(IApplicationDbContext db) : IQueryHandler<GetNodeImpactQuery, NodeImpactResponse>
{
    public async ValueTask<Result<NodeImpactResponse>> Handle(GetNodeImpactQuery query, CancellationToken cancellationToken)
    {
        var projectId = await db.NodeImpacts.Where(i => i.Id == query.Id).Select(i => (Guid?)i.ProjectId).SingleOrDefaultAsync(cancellationToken);
        if (projectId is null)
        {
            return VersioningErrors.ImpactNotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, projectId.Value, cancellationToken);
        return versioning.Impacts.Single(i => i.Id == query.Id).ToResponse(versioning);
    }
}
