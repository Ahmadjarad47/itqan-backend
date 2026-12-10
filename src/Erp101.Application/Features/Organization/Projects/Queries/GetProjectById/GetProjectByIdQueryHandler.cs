using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjectById;

internal sealed class GetProjectByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProjectByIdQuery, ProjectResponse>
{
    public async ValueTask<Result<ProjectResponse>> Handle(GetProjectByIdQuery query, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == query.Id, cancellationToken);
        return project is null ? ProjectErrors.NotFound : project.ToResponse(await ProjectRoots.IdAsync(db, project.Id, cancellationToken), await ProjectRoots.SourceCodeAsync(db, project, cancellationToken));
    }
}
