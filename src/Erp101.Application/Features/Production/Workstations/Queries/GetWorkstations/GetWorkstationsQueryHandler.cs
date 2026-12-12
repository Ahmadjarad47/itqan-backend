using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstations;

internal sealed class GetWorkstationsQueryHandler(IApplicationDbContext db, TimeProvider time)
    : IQueryHandler<GetWorkstationsQuery, IReadOnlyList<WorkstationListItem>>
{
    public async ValueTask<Result<IReadOnlyList<WorkstationListItem>>> Handle(GetWorkstationsQuery query, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        return await (
                from w in db.Workstations.AsNoTracking()
                join d in db.Departments on w.DepartmentId equals d.Id into departments
                from department in departments.DefaultIfEmpty()
                join l in db.Lines on w.LineId equals l.Id into lines
                from line in lines.DefaultIfEmpty()
                orderby w.Code
                select new WorkstationListItem(
                    w.Id,
                    w.Code,
                    w.Name,
                    w.Rates.Where(r => r.EffectiveFrom <= today).OrderByDescending(r => r.EffectiveFrom).Select(r => r.Rate).FirstOrDefault(), // L2
                    w.DepartmentId,
                    department == null ? null : department.Name,
                    db.Operations.Count(o => o.WorkstationId == w.Id),
                    db.StationOperations.Count(o => o.WorkstationId == w.Id),
                    w.LineId,
                    line == null ? null : line.Name))
            .ToListAsync(cancellationToken);
    }
}
