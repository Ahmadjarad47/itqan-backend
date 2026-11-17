using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.People.Employees.Queries.GetEmployees;

internal sealed class GetEmployeesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetEmployeesQuery, PagedList<EmployeeListItem>>
{
    public async ValueTask<Result<PagedList<EmployeeListItem>>> Handle(GetEmployeesQuery query, CancellationToken cancellationToken)
    {
        var employees = db.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // Names and titles are Arabic (no letter case); email is matched on Identity's upper-cased form.
            var term = query.Search.Trim();
            var upper = term.ToUpperInvariant();
            employees = employees.Where(e =>
                e.Name.Contains(term) || e.Title.Contains(term) || e.NormalizedEmail!.Contains(upper));
        }

        if (query.DepartmentId is { } departmentId)
        {
            employees = employees.Where(e => e.DepartmentId == departmentId);
        }

        if (query.RoleId is { } roleId)
        {
            employees = employees.Where(e => e.RoleId == roleId);
        }

        if (query.Active is { } active)
        {
            employees = employees.Where(e => e.IsActive == active);
        }

        var total = await employees.CountAsync(cancellationToken);
        var items = await (
                from e in employees
                join d in db.Departments on e.DepartmentId equals d.Id
                join r in db.Roles on e.RoleId equals r.Id
                orderby e.Name
                select new EmployeeListItem(e.Id, e.Name, e.Title, e.Email!, d.Id, d.Name, r.Id, r.Name, e.IsActive))
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        return new PagedList<EmployeeListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
