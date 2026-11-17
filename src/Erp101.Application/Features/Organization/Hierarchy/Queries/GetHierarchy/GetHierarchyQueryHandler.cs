using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Hierarchy.Queries.GetHierarchy;

/// <summary>Four small queries (company, programs, projects, models with unit counts) assembled in memory.</summary>
internal sealed class GetHierarchyQueryHandler(IApplicationDbContext db) : IQueryHandler<GetHierarchyQuery, HierarchyResponse>
{
    public async ValueTask<Result<HierarchyResponse>> Handle(GetHierarchyQuery query, CancellationToken cancellationToken)
    {
        var company = await db.CompanyProfiles.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        var programs = await db.Programs.AsNoTracking().OrderBy(p => p.Code).ToListAsync(cancellationToken);
        var projects = await db.Projects.AsNoTracking().OrderBy(p => p.Code).ToListAsync(cancellationToken);
        var models = await db.ProjectModels
            .AsNoTracking()
            .OrderBy(m => m.Code)
            .Select(m => new
            {
                m.Id,
                m.ProjectId,
                m.Code,
                m.Name,
                Units = new HierarchyUnitCounts(
                    m.Units.Count,
                    m.Units.Count(u => u.Status == SerialUnitStatus.Planned),
                    m.Units.Count(u => u.Status == SerialUnitStatus.InProduction),
                    m.Units.Count(u => u.Status == SerialUnitStatus.Testing),
                    m.Units.Count(u => u.Status == SerialUnitStatus.Delivered)),
            })
            .ToListAsync(cancellationToken);

        var modelsByProject = models.ToLookup(m => m.ProjectId, m => new HierarchyModel(m.Id, m.Code, m.Name, m.Units));
        HierarchyProject Node(Project p) => new(p.Id, p.Code, p.Name, p.Status, [.. modelsByProject[p.Id]]);
        var projectsByProgram = projects.Where(p => p.ProgramId is not null).ToLookup(p => p.ProgramId!.Value, Node);

        return new HierarchyResponse(
            new HierarchyCompany(company?.Code ?? string.Empty, company?.Name ?? string.Empty),
            [.. programs.Select(g => new HierarchyProgram(g.Id, g.Code, g.Name, [.. projectsByProgram[g.Id]]))],
            [.. projects.Where(p => p.ProgramId is null).Select(Node)]);
    }
}
