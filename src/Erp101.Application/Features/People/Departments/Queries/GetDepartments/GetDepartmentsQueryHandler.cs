using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Departments.Queries.GetDepartments;

internal sealed class GetDepartmentsQueryHandler(IApplicationDbContext db)
    : IQueryHandler<GetDepartmentsQuery, IReadOnlyList<DepartmentListItem>>
{
    public async ValueTask<Result<IReadOnlyList<DepartmentListItem>>> Handle(GetDepartmentsQuery query, CancellationToken cancellationToken) =>
        await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentListItem(d.Id, d.Name, d.Icon, db.Employees.Count(e => e.DepartmentId == d.Id)))
            .ToListAsync(cancellationToken);
}
