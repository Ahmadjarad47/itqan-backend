using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Common;

/// <summary>Loads a model with its units for a change, checking the client's version (If-Match) first.</summary>
internal static class ProjectModelLoader
{
    public static async Task<Result<ProjectModel>> ForChangeAsync(
        IApplicationDbContext db, Guid modelId, uint expectedVersion, CancellationToken cancellationToken)
    {
        var model = await db.ProjectModels.Include(m => m.Units).SingleOrDefaultAsync(m => m.Id == modelId, cancellationToken);
        if (model is null)
        {
            return ProjectModelErrors.NotFound;
        }

        return model.HasVersion(expectedVersion) ? model : Error.StaleVersion;
    }
}
