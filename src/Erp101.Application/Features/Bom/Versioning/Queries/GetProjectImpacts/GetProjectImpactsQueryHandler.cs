using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Versioning.Queries.GetProjectImpacts;

internal sealed class GetProjectImpactsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetProjectImpactsQuery, IReadOnlyList<NodeImpactResponse>>
{
    public async ValueTask<Result<IReadOnlyList<NodeImpactResponse>>> Handle(GetProjectImpactsQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == query.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, query.ProjectId, cancellationToken);
        IReadOnlyList<NodeImpactResponse> list = [.. versioning.Impacts
            .OrderBy(i => versioning.Nodes[i.InfluencerNodeId].Code, StringComparer.Ordinal)
            .ThenBy(i => versioning.Nodes[i.AffectedNodeId].Code, StringComparer.Ordinal)
            .Select(i => i.ToResponse(versioning))];
        return Result.Success(list);
    }
}
