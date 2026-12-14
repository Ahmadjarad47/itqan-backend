using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboard;

/// <summary>Every figure is counted by the database.</summary>
internal sealed class GetDashboardQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetDashboardQuery, DashboardResponse>
{
    private const int UpcomingDays = 7;
    private const int UpcomingRows = 7;

    public async ValueTask<Result<DashboardResponse>> Handle(GetDashboardQuery query, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } id)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        var caller = await access.GetAsync(id, cancellationToken);
        bool Sees(string permission) => caller?.Has(permission) ?? false;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var seesProjects = Sees(Permissions.ProjectsView);

        return new DashboardResponse(
            seesProjects ? await ProjectsAsync(cancellationToken) : null,
            seesProjects ? await ComponentsAsync(cancellationToken) : null,
            Sees(Permissions.ProcurementView) ? await PurchasesAsync(today, cancellationToken) : null,
            Sees(Permissions.ProductionView) ? await OperationsAsync(today, cancellationToken) : null,
            Sees(Permissions.TasksManage) ? await TasksAsync(cancellationToken) : null);
    }

    private async Task<ProjectFigures> ProjectsAsync(CancellationToken cancellationToken) => new(
        await db.Projects.CountAsync(cancellationToken),
        await db.Projects.CountAsync(p => p.Status == ProjectStatus.Active, cancellationToken));

    private async Task<ComponentFigures> ComponentsAsync(CancellationToken cancellationToken)
    {
        var total = await db.BomNodes.CountAsync(cancellationToken);
        var parts = await db.BomNodes.AsNoTracking()
            .Where(n => n.ParentId != null)
            .GroupBy(n => n.Decision)
            .Select(g => new { Decision = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        int Of(SourcingDecision? decision) => parts.Where(p => p.Decision == decision).Sum(p => p.Count);

        return new ComponentFigures(total, Of(SourcingDecision.Make), Of(SourcingDecision.Buy), Of(null), Of(SourcingDecision.Assemble));
    }

    private async Task<PurchaseFigures> PurchasesAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var requests = db.PurchaseRequests.AsNoTracking();
        var open = await requests.InState(PurchaseState.Open, today).CountAsync(cancellationToken);
        var late = await requests.InState(PurchaseState.Late, today).CountAsync(cancellationToken);
        var byStage = await requests
            .Select(p => new { Position = p.Stages.Where(s => !s.Done).Min(s => (int?)s.Position) })
            .GroupBy(p => p.Position)
            .Select(g => new { Position = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var stages = new int[PurchaseRequest.StageCount + 1];
        foreach (var group in byStage)
        {
            stages[group.Position is { } position ? position - 1 : PurchaseRequest.StageCount] += group.Count;
        }

        return new PurchaseFigures(open, late, stages);
    }

    private async Task<OperationFigures> OperationsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var unfinished = db.Operations.AsNoTracking().Where(o => !o.Completed);
        var running = await unfinished.CountAsync(o => o.EarliestStart <= today, cancellationToken);
        var late = await unfinished.CountAsync(o => o.LatestFinish < today, cancellationToken);

        var until = today.AddDays(UpcomingDays);
        var rows = await (
                from o in unfinished
                join n in db.BomNodes on o.NodeId equals n.Id
                where o.EarliestStart <= until
                orderby o.LatestFinish, o.Sequence, o.Id
                select new { Operation = o, NodeName = n.Name })
            .Take(UpcomingRows)
            .ToListAsync(cancellationToken);

        return new OperationFigures(running, late,
        [
            .. rows.Select(r => new UpcomingOperation(
                r.Operation.Id, r.Operation.NodeId, r.NodeName, r.Operation.Sequence, r.Operation.Name, r.Operation.Location,
                r.Operation.EarliestStart, r.Operation.LatestFinish, r.Operation.ProgressPercent, r.Operation.IsLateOn(today))),
        ]);
    }

    private async Task<TaskFigures> TasksAsync(CancellationToken cancellationToken)
    {
        var current = db.Tasks.AsNoTracking().Where(t => !t.Archived);
        return new TaskFigures(
            await current.CountAsync(t => t.Status == WorkTaskStatus.Active, cancellationToken),
            await current.CountAsync(t => t.Status == WorkTaskStatus.Sent, cancellationToken));
    }
}
