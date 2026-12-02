using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Application.Features.Inventory.ProductionOrders.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.ProductionOrders.Queries.ResolveConfiguration;

internal sealed class ResolveConfigurationQueryHandler(IApplicationDbContext db) : IQueryHandler<ResolveConfigurationQuery, ConfigurationPreviewResponse>
{
    public async ValueTask<Result<ConfigurationPreviewResponse>> Handle(ResolveConfigurationQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == query.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var versioning = await ProjectVersioning.LoadAsync(db, query.ProjectId, cancellationToken);
        var resolution = ConfigurationResolver.Resolve(
            [.. versioning.Nodes.Values],
            versioning.Versions,
            versioning.Impacts,
            [.. versioning.Links.Select(l => (l.InfluencerVersionId, l.AffectedVersionId))],
            query.Selections.ToDictionary(s => s.NodeId, s => s.VersionId));
        return await ConfigurationPreviews.BuildAsync(db, versioning, resolution, query.Quantity, cancellationToken);
    }
}
