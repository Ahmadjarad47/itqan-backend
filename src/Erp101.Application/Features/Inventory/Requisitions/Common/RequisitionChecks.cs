using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Common;

internal static class RequisitionChecks
{
    private const int MaxSequenceDigits = 9;

    /// <summary>The department, project, warehouse and every line's card exist.</summary>
    public static async Task<Result> ReferencesExistAsync(IApplicationDbContext db, RequisitionData data, CancellationToken cancellationToken)
    {
        if (data.DepartmentId is { } department && !await db.Departments.AnyAsync(d => d.Id == department, cancellationToken))
        {
            return RequisitionErrors.DepartmentNotFound;
        }

        if (data.ProjectId is { } project && !await db.Projects.AnyAsync(p => p.Id == project, cancellationToken))
        {
            return RequisitionErrors.ProjectNotFound;
        }

        if (data.WarehouseId is { } warehouse && !await db.Warehouses.AnyAsync(w => w.Id == warehouse, cancellationToken))
        {
            return RequisitionErrors.WarehouseNotFound;
        }

        var ids = data.Lines.Select(l => l.MaterialId).Distinct().ToList();
        return await db.Materials.CountAsync(m => ids.Contains(m.Id), cancellationToken) == ids.Count
            ? Result.Success()
            : RequisitionErrors.MaterialNotFound;
    }

    /// <summary>Q1: MR-&lt;year&gt;-&lt;NNN&gt;, one after the year's highest system number.</summary>
    public static async Task<string> NextNumberAsync(IApplicationDbContext db, int year, CancellationToken cancellationToken)
    {
        var prefix = $"MR-{year}-";
        var numbers = await db.Requisitions.Where(r => r.Number.StartsWith(prefix)).Select(r => r.Number).ToListAsync(cancellationToken);
        // A paper number may look like a system one. Absurdly long suffixes are ignored, so none can overflow the count,
        // and numbers already taken are skipped, so none can block it.
        var taken = numbers.ToHashSet(StringComparer.Ordinal);
        var next = numbers
            .Select(n => n[prefix.Length..] is { Length: <= MaxSequenceDigits } suffix && long.TryParse(suffix, out var value) && value > 0 ? value : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;
        while (taken.Contains($"{prefix}{next:000}"))
        {
            next++;
        }

        return $"{prefix}{next:000}";
    }
}
