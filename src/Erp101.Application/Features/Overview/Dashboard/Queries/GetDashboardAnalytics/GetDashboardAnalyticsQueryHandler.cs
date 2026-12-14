using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Caching;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Inventory.Reports.Queries.GetInventoryDashboard;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;
using ISender = Mediator.ISender;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Overview.Dashboard.Queries.GetDashboardAnalytics;

/// <summary>
/// Every figure is aggregated by the database: grouped counts and per-day totals, never whole entities. A section does not depend
/// on who asks, so each one is cached once per range and day in the area its data comes from, and dropped when that area changes.
/// The caller's permissions are applied after the cache, and a section the caller may not see is never read at all.
/// </summary>
internal sealed class GetDashboardAnalyticsQueryHandler(
    IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access, IVersionedCache cache, ISender sender)
    : IQueryHandler<GetDashboardAnalyticsQuery, AnalyticsResponse>
{
    private const int UpcomingDays = 7;
    private const int UpcomingRows = 7;
    private const int ListRows = 10;
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(1);

    public async ValueTask<Result<AnalyticsResponse>> Handle(GetDashboardAnalyticsQuery query, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } id)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        var caller = await access.GetAsync(id, cancellationToken);
        bool Sees(string permission) => caller?.Has(permission) ?? false;

        var now = time.GetUtcNow();
        var window = new AnalyticsWindow(DateOnly.FromDateTime(now.UtcDateTime), query.RangeDays);
        Task<T> Cached<T>(string area, string section, Func<CancellationToken, Task<T>> factory) =>
            cache.GetOrCreateAsync(area, $"analytics:{section}:{window.Range}:{window.Today:yyyy-MM-dd}", CacheLifetime, factory, cancellationToken);

        ProjectsSection? projects = null;
        ComponentsSection? components = null;
        if (Sees(Permissions.ProjectsView))
        {
            projects = await Cached(CacheAreas.Organization, "projects", ProjectsAsync);
            components = await Cached(CacheAreas.Organization, "components", ComponentsAsync);
        }

        PurchasesSection? purchases = null;
        if (Sees(Permissions.ProcurementView))
        {
            purchases = await Cached(CacheAreas.Purchases, "purchases", token => PurchasesAsync(window, token));
            if (!Sees(Permissions.CostingView))
            {
                purchases = purchases with { Spend = null }; // money is shown only to who may see costs
            }
        }

        var operations = Sees(Permissions.ProductionView)
            ? await Cached(CacheAreas.Production, "operations", token => OperationsAsync(window, token))
            : null;
        var tasks = Sees(Permissions.TasksManage)
            ? await Cached(CacheAreas.Tasks, "tasks", token => TasksAsync(window, token))
            : null;
        var stock = Sees(Permissions.InventoryView) ? await StockAsync(cancellationToken) : null;

        return new AnalyticsResponse(
            window.Range, window.BucketDays, window.From, window.Today, now,
            Kpis(projects, purchases, operations, tasks, stock),
            projects, components, purchases, operations, tasks, stock);
    }

    private static List<Kpi> Kpis(
        ProjectsSection? projects, PurchasesSection? purchases, OperationsSection? operations, TasksSection? tasks, StockSection? stock)
    {
        var kpis = new List<Kpi>();
        if (projects is not null)
        {
            kpis.Add(Kpi.Snapshot("projects.active", projects.Active));
        }

        if (purchases is not null)
        {
            kpis.Add(Kpi.Snapshot("purchases.open", purchases.Open));
            kpis.Add(Kpi.Snapshot("purchases.late", purchases.Late));
            kpis.Add(Kpi.Flow("purchases.opened", purchases.Opened));
            kpis.Add(Kpi.Flow("purchases.received", purchases.Received));
            if (purchases.Spend is { } spend)
            {
                kpis.Add(Kpi.Flow("purchases.spend", spend));
            }
        }

        if (operations is not null)
        {
            kpis.Add(Kpi.Snapshot("operations.running", operations.Running));
            kpis.Add(Kpi.Snapshot("operations.late", operations.Late));
            kpis.Add(Kpi.Flow("operations.completed", operations.Completed));
        }

        if (tasks is not null)
        {
            kpis.Add(Kpi.Snapshot("tasks.active", tasks.ByStatus[(int)WorkTaskStatus.Active]));
            kpis.Add(Kpi.Snapshot("tasks.overdue", tasks.Overdue));
            kpis.Add(Kpi.Flow("tasks.created", tasks.Created));
            kpis.Add(Kpi.Flow("tasks.completed", tasks.Completed));
        }

        if (stock is not null)
        {
            kpis.Add(Kpi.Snapshot("stock.value", stock.Value));
            kpis.Add(Kpi.Snapshot("stock.low", stock.Low + stock.Empty));
        }

        return kpis;
    }

    private async Task<ProjectsSection> ProjectsAsync(CancellationToken cancellationToken)
    {
        var groups = await db.Projects.AsNoTracking()
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var byStatus = new int[Enum.GetValues<ProjectStatus>().Length];
        foreach (var group in groups)
        {
            byStatus[(int)group.Status] += group.Count;
        }

        return new ProjectsSection(byStatus.Sum(), byStatus[(int)ProjectStatus.Active], byStatus);
    }

    private async Task<ComponentsSection> ComponentsAsync(CancellationToken cancellationToken)
    {
        var groups = await db.BomNodes.AsNoTracking()
            .GroupBy(n => new { Root = n.ParentId == null, n.Decision })
            .Select(g => new { g.Key.Root, g.Key.Decision, Count = g.Count() })
            .ToListAsync(cancellationToken);
        int Of(SourcingDecision? decision) => groups.Where(g => !g.Root && g.Decision == decision).Sum(g => g.Count);

        return new ComponentsSection(groups.Sum(g => g.Count), Of(SourcingDecision.Make), Of(SourcingDecision.Buy), Of(null), Of(SourcingDecision.Assemble));
    }

    private async Task<PurchasesSection> PurchasesAsync(AnalyticsWindow window, CancellationToken cancellationToken)
    {
        var today = window.Today;
        var since = window.PreviousFrom;
        var sinceAt = window.PreviousFromAt;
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

        var opened = await requests
            .Where(p => p.CreatedAt >= sinceAt)
            .GroupBy(p => p.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // Received goods and placed orders both come from a stage's date: one pass for the two.
        var staged = await requests
            .SelectMany(
                p => p.Stages.Where(s => s.Done && s.Date >= since && s.Date <= today
                    && (s.Key == PurchaseStageKey.WarehouseReceipt || s.Key == PurchaseStageKey.PoCreated)),
                (p, s) => new { s.Key, Day = s.Date!.Value, Value = (p.UnitPrice ?? 0) * p.Quantity })
            .GroupBy(x => new { x.Key, x.Day })
            .Select(g => new { g.Key.Key, g.Key.Day, Count = g.Count(), Value = g.Sum(x => x.Value) })
            .ToListAsync(cancellationToken);

        var mostLate = await requests.Late(today)
            .OrderBy(p => p.RevisedEta ?? p.Eta).ThenBy(p => p.Number)
            .Select(p => new
            {
                p.Id,
                p.Number,
                p.Title,
                Supplier = db.Suppliers.Where(s => s.Id == p.SupplierId).Select(s => s.Name).FirstOrDefault(),
                Eta = (p.RevisedEta ?? p.Eta)!.Value,
            })
            .Take(ListRows)
            .ToListAsync(cancellationToken);

        return new PurchasesSection(
            open,
            late,
            window.Split(opened.Select(o => (DateOnly.FromDateTime(o.Day), (decimal)o.Count))),
            window.Split(staged.Where(s => s.Key == PurchaseStageKey.WarehouseReceipt).Select(s => (s.Day, (decimal)s.Count))),
            stages,
            [.. mostLate.Select(p => new LatePurchase(p.Id, p.Number, p.Title, p.Supplier, p.Eta, Math.Max(0, today.DayNumber - p.Eta.DayNumber)))],
            window.Split(staged.Where(s => s.Key == PurchaseStageKey.PoCreated).Select(s => (s.Day, s.Value))));
    }

    private async Task<OperationsSection> OperationsAsync(AnalyticsWindow window, CancellationToken cancellationToken)
    {
        var today = window.Today;
        var since = window.PreviousFrom;
        var until = today.AddDays(UpcomingDays);
        var unfinished = db.Operations.AsNoTracking().Where(o => !o.Completed);

        var groups = await unfinished
            .GroupBy(o => new { o.Location, Started = o.EarliestStart <= today, Late = o.LatestFinish < today })
            .Select(g => new { g.Key.Location, g.Key.Started, g.Key.Late, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var byLocation = new int[Enum.GetValues<OperationLocation>().Length];
        foreach (var group in groups)
        {
            byLocation[(int)group.Location] += group.Count;
        }

        var completed = await db.Operations.AsNoTracking()
            .Where(o => o.Completed && o.ActualFinish >= since && o.ActualFinish <= today)
            .GroupBy(o => o.ActualFinish!.Value)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var upcoming = await RowsAsync(unfinished.Where(o => o.EarliestStart <= until), UpcomingRows, today, cancellationToken);
        var mostLate = await RowsAsync(unfinished.Where(o => o.LatestFinish < today), ListRows, today, cancellationToken);

        return new OperationsSection(
            groups.Where(g => g.Started).Sum(g => g.Count),
            groups.Where(g => g.Late).Sum(g => g.Count),
            byLocation,
            window.Split(completed.Select(c => (c.Day, (decimal)c.Count))),
            upcoming,
            mostLate);
    }

    /// <summary>The first rows by latest finish, with only the columns shown.</summary>
    private async Task<List<OperationRow>> RowsAsync(
        IQueryable<RoutingOperation> operations, int rows, DateOnly today, CancellationToken cancellationToken) =>
        await (
                from o in operations
                join n in db.BomNodes on o.NodeId equals n.Id
                orderby o.LatestFinish, o.Sequence, o.Id
                select new OperationRow(
                    o.Id, o.NodeId, n.Name, o.Sequence, o.Name, o.Location, o.EarliestStart, o.LatestFinish, o.ProgressPercent,
                    !o.Completed && o.LatestFinish < today))
            .Take(rows)
            .ToListAsync(cancellationToken);

    private async Task<TasksSection> TasksAsync(AnalyticsWindow window, CancellationToken cancellationToken)
    {
        var today = window.Today;
        var sinceAt = window.PreviousFromAt;
        var current = db.Tasks.AsNoTracking().Where(t => !t.Archived);

        var groups = await current
            .GroupBy(t => new { t.Status, Overdue = t.Status != WorkTaskStatus.Completed && t.EndDate < today })
            .Select(g => new { g.Key.Status, g.Key.Overdue, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var byStatus = new int[Enum.GetValues<WorkTaskStatus>().Length];
        foreach (var group in groups)
        {
            byStatus[(int)group.Status] += group.Count;
        }

        var created = await db.Tasks.AsNoTracking()
            .Where(t => t.CreatedAt >= sinceAt)
            .GroupBy(t => t.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var completed = await db.Tasks.AsNoTracking()
            .SelectMany(t => t.History)
            .Where(e => e.Status == WorkTaskStatus.Completed && e.At >= sinceAt)
            .GroupBy(e => e.At.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var mostOverdue = await current
            .Where(t => t.Status != WorkTaskStatus.Completed && t.EndDate < today)
            .OrderBy(t => t.EndDate).ThenBy(t => t.Number)
            .Select(t => new { t.Id, t.Number, t.Title, t.Status, t.EndDate })
            .Take(ListRows)
            .ToListAsync(cancellationToken);

        return new TasksSection(
            byStatus,
            groups.Where(g => g.Overdue).Sum(g => g.Count),
            window.Split(created.Select(c => (DateOnly.FromDateTime(c.Day), (decimal)c.Count))),
            window.Split(completed.Select(c => (DateOnly.FromDateTime(c.Day), (decimal)c.Count))),
            [.. mostOverdue.Select(t => new OverdueTask(t.Id, t.Number, t.Title, t.Status, t.EndDate, today.DayNumber - t.EndDate.DayNumber))]);
    }

    /// <summary>Taken from the inventory dashboard, which is already cached per inventory change.</summary>
    private async Task<StockSection?> StockAsync(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetInventoryDashboardQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return null;
        }

        var totals = result.Value.Totals;
        return new StockSection(totals.Materials, totals.StockValue, totals.Empty, totals.Low);
    }
}
