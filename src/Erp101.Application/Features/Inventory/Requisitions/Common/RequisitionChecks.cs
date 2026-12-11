using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Inventory.Requisitions.Common;

internal static class RequisitionChecks
{
    private const int MaxSequenceDigits = 9;

    /// <summary>The department, project, warehouse and every line's card exist. The warehouse and the cards are held until the
    /// requisition is saved, so none can be deleted in between.</summary>
    public static async Task<Result> ReferencesExistAsync(
        IApplicationDbContext db, IDbLocks locks, RequisitionData data, CancellationToken cancellationToken)
    {
        if (data.DepartmentId is { } department && !await db.Departments.AnyAsync(d => d.Id == department, cancellationToken))
        {
            return RequisitionErrors.DepartmentNotFound;
        }

        if (data.ProjectId is { } project && !await db.Projects.AnyAsync(p => p.Id == project, cancellationToken))
        {
            return RequisitionErrors.ProjectNotFound;
        }

        if (data.WarehouseId is { } warehouse && !await locks.LockRowAsync<Warehouse>(warehouse, RowLock.Share, cancellationToken))
        {
            return RequisitionErrors.WarehouseNotFound;
        }

        foreach (var id in data.Lines.Select(l => l.MaterialId).Distinct().Order())
        {
            if (!await locks.LockRowAsync<Material>(id, RowLock.Share, cancellationToken))
            {
                return RequisitionErrors.MaterialNotFound;
            }
        }

        return Result.Success();
    }

    /// <summary>Q1: MR-&lt;year&gt;-&lt;NNN&gt;, one after the year's highest system number.</summary>
    /// <remarks>From the year's counter (number_counters), floored at the highest number in the table: system requisitions raised at the
    /// same moment get different numbers instead of failing as duplicates. A number a paper form already took is skipped.</remarks>
    public static async Task<string> NextNumberAsync(IApplicationDbContext db, INumberSequence sequence, int year, CancellationToken cancellationToken)
    {
        var prefix = $"MR-{year}-";
        var numbers = await db.Requisitions.Where(r => r.Number.StartsWith(prefix)).Select(r => r.Number).ToListAsync(cancellationToken);
        // A paper number may look like a system one. Absurdly long suffixes are ignored, so none can overflow the count,
        // and numbers already taken are skipped, so none can block it.
        var taken = numbers.ToHashSet(StringComparer.Ordinal);
        var next = numbers
            .Select(n => n[prefix.Length..] is { Length: <= MaxSequenceDigits } suffix && long.TryParse(suffix, out var value) && value > 0 ? value : 0)
            .DefaultIfEmpty(0)
            .Max();
        var floor = (int)Math.Min(next, int.MaxValue - 1);
        string number;
        do
        {
            floor = await sequence.NextAsync(prefix.TrimEnd('-'), floor, cancellationToken);
            number = $"{prefix}{floor:000}";
        }
        while (taken.Contains(number));
        return number;
    }
}
