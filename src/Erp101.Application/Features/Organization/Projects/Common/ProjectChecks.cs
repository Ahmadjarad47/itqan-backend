using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Common;

internal static class ProjectChecks
{
    /// <summary>P5: no program is fine; a given program must exist.</summary>
    public static async Task<Result> ProgramExistsAsync(IApplicationDbContext db, Guid? programId, CancellationToken cancellationToken) =>
        programId is not { } id || await db.Programs.AnyAsync(p => p.Id == id, cancellationToken)
            ? Result.Success()
            : ProjectErrors.ProgramNotFound;
}
