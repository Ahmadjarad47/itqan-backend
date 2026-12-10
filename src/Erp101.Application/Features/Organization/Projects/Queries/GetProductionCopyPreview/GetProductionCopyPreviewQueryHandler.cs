using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProductionCopyPreview;

internal sealed class GetProductionCopyPreviewQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetProductionCopyPreviewQuery, ProductionCopyPreviewResponse>
{
    public async ValueTask<Result<ProductionCopyPreviewResponse>> Handle(GetProductionCopyPreviewQuery query, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == query.Id, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (!project.IsTemplate)
        {
            return ProjectErrors.NotTemplate; // T2
        }

        var source = await ProductionCopySource.LoadAsync(db, project, cancellationToken);
        var counts = source.Counts();
        var code = query.Code?.Trim() ?? string.Empty;
        var conflicts = code.Length == 0 ? [] : await ProductionCopySource.ConflictsAsync(db, source.NewCodes(code), cancellationToken);
        if (code.Length > 0 && await db.Projects.IgnoreQueryFilters().AnyAsync(p => p.Code == code, cancellationToken) && !conflicts.Contains(code))
        {
            conflicts.Add(code);
        }

        return new ProductionCopyPreviewResponse(
            counts.NodeCount, counts.VariableCount, counts.VersionCount, counts.ImpactCount, counts.FileCount, counts.FileBytes, counts.OperationCount,
            code.Length == 0 ? string.Empty : ProductionCopyCodes.PrefixOf(code),
            conflicts);
    }
}
