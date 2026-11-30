using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Queries.GetDepartmentReport;

internal sealed class GetDepartmentReportQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetDepartmentReportQuery, IReadOnlyList<DepartmentTaskReport>>
{
    public async ValueTask<Result<IReadOnlyList<DepartmentTaskReport>>> Handle(GetDepartmentReportQuery query, CancellationToken cancellationToken)
    {
        // one narrow row per task: the progress of each is needed for the average, not the task itself
        var tasks = await db.Tasks.AsNoTracking()
            .Select(t => new
            {
                t.DepartmentId,
                t.Status,
                t.TargetQuantity,
                Done = t.Progress.Sum(p => p.CompletedQuantity),
                Issues = t.Progress.Count(p => !p.QualityOk),
            })
            .ToListAsync(cancellationToken);
        var departments = await db.Departments.AsNoTracking()
            .Select(d => new { d.Id, d.Name })
            .ToListAsync(cancellationToken);
        var byDepartment = tasks.ToLookup(t => t.DepartmentId);

        return departments
            .Where(d => byDepartment.Contains(d.Id))
            .OrderBy(d => d.Name, StringComparer.Ordinal)
            .Select(d => new DepartmentTaskReport(
                d.Id,
                d.Name,
                byDepartment[d.Id].Count(),
                byDepartment[d.Id].Count(t => t.Status == WorkTaskStatus.Active),
                byDepartment[d.Id].Count(t => t.Status == WorkTaskStatus.Completed),
                byDepartment[d.Id].Sum(t => t.Done),
                byDepartment[d.Id].Sum(t => t.Issues),
                Math.Round(byDepartment[d.Id].Average(t => WorkTask.ProgressOf(t.Status, t.Done, t.TargetQuantity)), 2)))
            .ToList();
    }
}
