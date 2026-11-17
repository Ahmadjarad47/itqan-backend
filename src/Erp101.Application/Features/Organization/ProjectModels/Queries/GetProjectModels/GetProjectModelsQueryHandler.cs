using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetProjectModels;

internal sealed class GetProjectModelsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetProjectModelsQuery, IReadOnlyList<ProjectModelResponse>>
{
    public async ValueTask<Result<IReadOnlyList<ProjectModelResponse>>> Handle(GetProjectModelsQuery query, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == query.ProjectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var models = await db.ProjectModels
            .AsNoTracking()
            .Include(m => m.Units)
            .Where(m => m.ProjectId == query.ProjectId)
            .OrderBy(m => m.Code)
            .ToListAsync(cancellationToken);

        return models.ConvertAll(m => m.ToResponse());
    }
}
