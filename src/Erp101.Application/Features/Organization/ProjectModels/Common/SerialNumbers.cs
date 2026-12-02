using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Common;

/// <summary>Spec 13, C15: the project-wide running number of serial units.</summary>
internal static class SerialNumbers
{
    /// <summary>The named lock that serialises numbering inside one project (take it inside a transaction, before row locks).</summary>
    public const string Lock = "project-serials";

    /// <summary>
    /// The highest number any unit of the project ever had, deleted ones included, so a number is never given twice. The caller holds
    /// <see cref="Lock"/> so two models of the project cannot take the same number.
    /// </summary>
    public static async Task<int> HighestAsync(IApplicationDbContext db, Guid projectId, CancellationToken cancellationToken) =>
        await db.ProjectModels.IgnoreQueryFilters()
            .Where(m => m.ProjectId == projectId)
            .SelectMany(m => m.Units)
            .MaxAsync(u => (int?)u.Number, cancellationToken) ?? 0;
}
