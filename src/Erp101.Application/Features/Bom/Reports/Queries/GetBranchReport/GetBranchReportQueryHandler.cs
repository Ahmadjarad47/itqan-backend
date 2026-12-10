using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Reports;
using Erp101.Application.Features.Bom.Costing.Common;
using Erp101.Application.Features.Bom.Reports.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Reports.Queries.GetBranchReport;

/// <summary>One project's tree, the routes of the branch, its purchases and tasks, each read once; the arithmetic is the builder's.</summary>
internal sealed class GetBranchReportQueryHandler(
    IApplicationDbContext db, IUserContext user, IAccessService access, TimeProvider time, IBranchReportWorkbook workbook)
    : IQueryHandler<GetBranchReportQuery, BranchReportFile>
{
    public async ValueTask<Result<BranchReportFile>> Handle(GetBranchReportQuery query, CancellationToken cancellationToken)
    {
        var projectId = await db.BomNodes.AsNoTracking().Where(n => n.Id == query.NodeId)
            .Select(n => (Guid?)n.ProjectId).SingleOrDefaultAsync(cancellationToken);
        var project = projectId is null
            ? null
            : await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(p => new { p.Id, p.Code, p.Name, p.ProductionQuantity })
                .SingleOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return BomNodeErrors.NotFound;
        }

        var nodes = await db.BomNodes.AsNoTracking().Include(n => n.Materials).Where(n => n.ProjectId == project.Id).ToListAsync(cancellationToken);
        var tree = new BomTree(nodes);
        if (tree.Node(query.NodeId) is not { } node)
        {
            return BomNodeErrors.NotFound;
        }

        var ids = tree.Descendants(node.Id).Select(n => n.Id).Append(node.Id).ToList();
        var seesCost = user.UserId is { } userId && ((await access.GetAsync(userId, cancellationToken))?.Has(Permissions.CostingView) ?? false);

        var routes = (await db.Operations.AsNoTracking().Include(o => o.Consumables)
                .Where(o => ids.Contains(o.NodeId))
                .ToListAsync(cancellationToken))
            .OrderBy(o => o.Sequence)
            .ToLookup(o => o.NodeId);
        var bought = await PurchaseProgress.ByNodeAsync(db, [project.Id], cancellationToken);

        var purchases = await db.PurchaseRequests.AsNoTracking().Include(p => p.Stages).Include(p => p.Awards)
            .Where(p => p.ProjectId == project.Id && p.NodeId != null && ids.Contains(p.NodeId.Value))
            .ToListAsync(cancellationToken);
        var tasks = await db.Tasks.AsNoTracking()
            .Where(t => t.ProjectId == project.Id && t.NodeId != null && ids.Contains(t.NodeId.Value))
            .ToListAsync(cancellationToken);

        var people = tasks.Select(t => t.AssigneeId).Concat(ids.Select(id => tree.Node(id)?.OwnerId).OfType<Guid>()).Distinct().ToList();
        var employees = await db.Employees.AsNoTracking().Where(e => people.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e.Name, cancellationToken);
        var supplierIds = purchases.SelectMany(p => p.Awards.Select(a => a.SupplierId).Concat(p.SupplierId is { } s ? [s] : [])).Distinct().ToList();
        var suppliers = await db.Suppliers.AsNoTracking().Where(s => supplierIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var company = await db.CompanyProfiles.AsNoTracking().Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        IReadOnlyDictionary<Guid, CostLine>? costLines = null;
        if (seesCost)
        {
            var used = nodes.SelectMany(n => n.Materials.Select(m => m.MaterialId))
                .Concat(routes.SelectMany(r => r).SelectMany(o => o.Consumables.Select(c => c.MaterialId)))
                .Distinct()
                .ToList();
            var materialCosts = await db.Materials.AsNoTracking().Where(m => used.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.UnitCost, cancellationToken);
            var groupCosts = await db.OperationGroups.AsNoTracking().ToDictionaryAsync(g => g.Id, g => g.UnitCost, cancellationToken);
            costLines = CostRollup.Lines(tree, node.Id, routes, materialCosts, groupCosts, project.ProductionQuantity);
        }

        var now = time.GetUtcNow();
        var report = BranchReportBuilder.Build(new BranchReportInput(
            company, project.Code, project.Name, project.ProductionQuantity, tree, node, routes, bought, purchases, suppliers, tasks, employees, costLines, now));

        return new BranchReportFile($"تقرير-{FileSafe(node.Code)}-{now:yyyy-MM-dd}.xlsx", workbook.Write(report));
    }

    private static string FileSafe(string code) =>
        string.Concat(code.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c is '"' ? '-' : c));
}
