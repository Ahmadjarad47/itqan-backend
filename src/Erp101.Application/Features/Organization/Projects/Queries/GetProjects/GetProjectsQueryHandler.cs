using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Common.Pagination;
using Erp101.Domain.Bom;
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

        projects = projects.Where(p => p.Kind == query.Kind); // spec 19

        var total = await projects.CountAsync(cancellationToken);
        var page = await (
                from p in projects
                join g in db.Programs on p.ProgramId equals g.Id into programs
                from g in programs.DefaultIfEmpty()
                join s in db.Projects on p.SourceProjectId equals s.Id into sources
                from s in sources.DefaultIfEmpty()
                orderby p.Code
                select new
                {
                    p.Id,
                    p.Code,
                    p.Name,
                    p.Customer,
                    p.ProgramId,
                    ProgramCode = g == null ? null : g.Code,
                    p.ProductionQuantity,
                    p.DueDate,
                    p.Status,
                    ModelCount = db.ProjectModels.Count(m => m.ProjectId == p.Id),
                    p.Kind,
                    p.SourceProjectId,
                    SourceCode = s == null ? null : s.Code,
                    p.CopyNumber,
                })
            .Skip(query.Page.Skip)
            .Take(query.Page.Take)
            .ToListAsync(cancellationToken);

        // Tree figures for the projects on this page only: one query, computed in memory.
        var ids = page.Select(p => p.Id).ToList();
        var trees = (await db.BomNodes.AsNoTracking().Where(n => ids.Contains(n.ProjectId)).ToListAsync(cancellationToken))
            .GroupBy(n => n.ProjectId)
            .ToDictionary(g => g.Key, g => new BomTree(g));

        var items = page.Select(p =>
        {
            var root = trees.TryGetValue(p.Id, out var tree) ? tree.Root : null;
            return new ProjectListItem(
                p.Id,
                p.Code,
                p.Name,
                p.Customer,
                p.ProgramId,
                p.ProgramCode,
                p.ProductionQuantity,
                p.DueDate,
                p.Status,
                p.ModelCount,
                root?.Id,
                root is null ? 0 : tree!.Depth() + 1,
                root is null ? 0 : tree!.Children(root.Id).Count,
                p.Kind,
                p.SourceProjectId,
                p.SourceCode,
                p.CopyNumber);
        }).ToList();

        return new PagedList<ProjectListItem>(items, Math.Max(query.Page.Page, 1), query.Page.Take, total);
    }
}
