using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Queries.GetProjects;

internal sealed class GetProjectsQueryHandler(IApplicationDbContext db) : IQueryHandler<GetProjectsQuery, PagedList<ProjectListItem>>
{
    public async ValueTask<Result<PagedList<ProjectListItem>>> Handle(GetProjectsQuery query, CancellationToken cancellationToken)
    {
        var projects = db.Projects.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            projects = projects.Where(p => p.Code.Contains(term) || p.Name.Contains(term) || p.Customer.Contains(term));
        }

        if (query.ProgramId is { } programId)
        {
            projects = projects.Where(p => p.ProgramId == programId);
        }

        if (query.Status is { } status)
        {
            projects = projects.Where(p => p.Status == status);
        }

        var total = await projects.CountAsync(cancellationToken);
        var items = await (
                from p in projects
                join g in db.Programs on p.ProgramId equals g.Id into programs
                from g in programs.DefaultIfEmpty()
                orderby p.Code
                select new ProjectListItem(
                    p.Id,
                    p.Code,
                    p.Name,
                    p.Customer,
                    p.ProgramId,
                    g == null ? null : g.Code,
                    p.ProductionQuantity,
                    p.DueDate,
                    p.Status,
                    db.ProjectModels.Count(m => m.ProjectId == p.Id)))
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        return new PagedList<ProjectListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
