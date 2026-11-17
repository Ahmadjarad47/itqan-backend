using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetProjectModelById;

internal sealed class GetProjectModelByIdQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProjectModelByIdQuery, ProjectModelResponse>
{
    public async ValueTask<Result<ProjectModelResponse>> Handle(GetProjectModelByIdQuery query, CancellationToken cancellationToken)
    {
        var model = await db.ProjectModels.AsNoTracking().Include(m => m.Units).SingleOrDefaultAsync(m => m.Id == query.Id, cancellationToken);
        return model is null ? ProjectModelErrors.NotFound : model.ToResponse();
    }
}
