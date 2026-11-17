using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Production.Workstations.Queries.GetWorkstations;

internal sealed class GetWorkstationsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetWorkstationsQuery, IReadOnlyList<WorkstationListItem>>
{
    public async ValueTask<Result<IReadOnlyList<WorkstationListItem>>> Handle(GetWorkstationsQuery query, CancellationToken cancellationToken) =>
        await (
                from w in db.Workstations.AsNoTracking()
                join d in db.Departments on w.DepartmentId equals d.Id
                orderby w.Code
                select new WorkstationListItem(
                    w.Id, w.Code, w.Name, w.HourlyRate, w.DepartmentId, d.Name, db.Operations.Count(o => o.WorkstationId == w.Id)))
            .ToListAsync(cancellationToken);
}
