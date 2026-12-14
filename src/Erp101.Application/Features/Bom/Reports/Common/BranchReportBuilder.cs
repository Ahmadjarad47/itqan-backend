using Erp101.Application.Abstractions.Reports;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;

namespace Erp101.Application.Features.Bom.Reports.Common;

/// <summary>Arithmetic of the branch report (spec 16): reuses the domain's progress and cost rollups, adds nothing of its own.</summary>
internal static class BranchReportBuilder
{
    public static BranchReport Build(BranchReportInput input)
    {
        var today = DateOnly.FromDateTime(input.Now.UtcDateTime);
        var tree = input.Tree;
        var children = tree.Children(input.Node.Id);
        IReadOnlyList<BomNode> heads = children.Count > 0 ? children : [input.Node];

        var sections = new List<BranchReportSection>();
        var remaining = new List<BranchReportRemaining>();
        var tasks = new List<BranchReportTask>();
        var purchases = new List<BranchReportPurchase>();
        var allItems = new List<BranchReportItem>();

        foreach (var head in heads)
        {
            var items = new List<BranchReportItem>();
            var headPurchases = new List<BranchReportPurchase>();
            var headTasks = new List<BranchReportTask>();
            foreach (var (node, level) in Subtree(tree, head, input.Node))
            {
                var item = Item(input, node, level, today);
                items.Add(item);
                headTasks.AddRange(input.Tasks.Where(t => t.NodeId == node.Id).OrderBy(t => t.EndDate).ThenBy(t => t.Number).Select(t =>
                    new BranchReportTask(head.Code, node.Code, node.Name, t.Number, TaskTitle(t), input.EmployeeNames.GetValueOrDefault(t.AssigneeId), t.Status, t.EndDate, IsLate(t, today))));
                headPurchases.AddRange(input.Purchases.Where(p => p.NodeId == node.Id).OrderBy(p => p.CreatedAt).Select(p =>
                    new BranchReportPurchase(head.Code, node.Code, node.Name, p.Number, PurchaseLabels.Status(p), p.Stages.Count(s => s.Done), PurchaseRequest.StageCount,
                        Suppliers(input, p), p.RevisedEta ?? p.Eta, p.IsReceived)));
                if (item.Status != BranchItemStatus.Done)
                {
                    remaining.Add(new BranchReportRemaining(head.Code, node.Code, node.Name, level, node.Decision, item.OwnerName, item.Progress, Missing(node, item, tree)));
                }
            }

            var root = items[0];
            sections.Add(new BranchReportSection(head.Code, head.Name, root, Totals(items, headPurchases, headTasks, root), items));
            allItems.AddRange(items);
            tasks.AddRange(headTasks);
            purchases.AddRange(headPurchases);
        }

        // The whole branch: the chosen node's own rolled-up progress and cost, over every item under it (itself included).
        var top = children.Count > 0 ? Item(input, input.Node, 0, today) : sections[0].Root;
        IReadOnlyList<BranchReportItem> wholeBranch = children.Count > 0 ? [top, .. allItems] : allItems;
        if (children.Count > 0 && top.Status != BranchItemStatus.Done)
        {
            remaining.Add(new BranchReportRemaining(input.Node.Code, input.Node.Code, input.Node.Name, 0, input.Node.Decision, top.OwnerName, top.Progress, Missing(input.Node, top, tree)));
        }

        return new BranchReport(
            input.CompanyName,
            input.Node.Code,
            input.Node.Name,
            input.ProjectCode,
            input.ProjectName,
            input.ProductionQuantity,
            input.Now,
            input.CostLines is not null,
            Totals(wholeBranch, purchases, tasks, top),
            sections,
            [.. remaining.OrderBy(r => r.Level)],
            tasks,
            purchases);
    }

    /// <summary>The head and everything below it, depth first. Levels count from the chosen node.</summary>
    private static List<(BomNode Node, int Level)> Subtree(BomTree tree, BomNode head, BomNode chosen)
    {
        var result = new List<(BomNode, int)>();
        var seen = new HashSet<Guid>();
        Visit(head, head.Id == chosen.Id ? 0 : 1);
        return result;

        void Visit(BomNode node, int level)
        {
            if (!seen.Add(node.Id) || level > BomTree.MaxDepth)
            {
                return;
            }

            result.Add((node, level));
            foreach (var child in tree.Children(node.Id))
            {
                Visit(child, level + 1);
            }
        }
    }

    private static BranchReportItem Item(BranchReportInput input, BomNode node, int level, DateOnly today)
    {
        var tree = input.Tree;
        var lot = input.ProductionQuantity * tree.QuantityPerEndProduct(node.Id);
        var progress = Math.Round(ProgressRollup.Of(tree, node.Id, input.Routes, input.PurchaseProgress, input.ProductionQuantity), 1);
        var status = progress >= 100 ? BranchItemStatus.Done : progress > 0 ? BranchItemStatus.InProgress : BranchItemStatus.NotStarted;

        BranchReportOperations? operations = null;
        if (node.Decision != SourcingDecision.Buy)
        {
            var route = input.Routes[node.Id].ToList();
            if (route.Count > 0)
            {
                var steps = route.Select(o => (Operation: o, Progress: OperationCosting.Progress(o, lot))).ToList();
                var done = steps.Count(s => s.Operation.Completed || s.Progress >= 100);
                var started = steps.Count(s => !(s.Operation.Completed || s.Progress >= 100) && s.Progress > 0);
                var planned = route.Sum(o => o.PlannedHours);
                var doneHours = steps.Sum(s => s.Operation.PlannedHours * s.Progress / 100);
                operations = new BranchReportOperations(
                    route.Count, done, started, route.Count - done - started, Math.Round(planned, 2), Math.Round(doneHours, 2), Math.Round(planned - doneHours, 2));
            }
        }

        BranchReportPurchaseInfo? purchase = null;
        if (node.Decision == SourcingDecision.Buy
            && input.Purchases.Where(p => p.NodeId == node.Id).OrderBy(p => p.CreatedAt).LastOrDefault() is { } request)
        {
            purchase = new BranchReportPurchaseInfo(
                request.Number, PurchaseLabels.Status(request), request.Stages.Count(s => s.Done), PurchaseRequest.StageCount,
                Suppliers(input, request), request.RevisedEta ?? request.Eta, request.IsReceived);
        }

        var own = input.Tasks.Where(t => t.NodeId == node.Id).ToList();
        var counts = new BranchReportTaskCounts(
            own.Count, own.Count(t => t.Status == WorkTaskStatus.Completed), own.Count(IsOpen), own.Count(t => IsLate(t, today)));

        BranchReportCost? cost = null;
        if (input.CostLines?.GetValueOrDefault(node.Id) is { } line)
        {
            var total = line.UnitCost * lot;
            var executed = total * progress / 100;
            cost = new BranchReportCost(Math.Round(line.UnitCost, 2), Math.Round(total, 2), Math.Round(executed, 2), Math.Round(total - executed, 2));
        }

        return new BranchReportItem(
            node.Code,
            node.Name,
            level,
            node.Decision,
            node.OwnerId is { } owner ? input.EmployeeNames.GetValueOrDefault(owner) : null,
            node.IsRoot ? 1 : node.Quantity,
            node.Unit,
            lot,
            progress,
            status,
            operations,
            purchase,
            counts,
            cost);
    }

    private static BranchReportTotals Totals(
        IReadOnlyList<BranchReportItem> items, List<BranchReportPurchase> purchases, List<BranchReportTask> tasks, BranchReportItem top)
    {
        var ops = items.Select(i => i.Operations).OfType<BranchReportOperations>().ToList();
        var received = purchases.Count(p => p.Received);
        return new BranchReportTotals(
            top.Progress,
            items.Count,
            items.Count(i => i.Status == BranchItemStatus.Done),
            items.Count(i => i.Status == BranchItemStatus.InProgress),
            items.Count(i => i.Status == BranchItemStatus.NotStarted),
            items.Count(i => i.Decision == SourcingDecision.Make),
            items.Count(i => i.Decision == SourcingDecision.Buy),
            items.Count(i => i.Decision == SourcingDecision.Assemble),
            items.Count(i => i.Decision is null),
            ops.Sum(o => o.Total),
            ops.Sum(o => o.Done),
            ops.Sum(o => o.InProgress),
            ops.Sum(o => o.NotStarted),
            ops.Sum(o => o.PlannedHours),
            ops.Sum(o => o.DoneHours),
            ops.Sum(o => o.RemainingHours),
            purchases.Count,
            received,
            purchases.Count - received,
            tasks.Count,
            tasks.Count(t => t.Status == WorkTaskStatus.Completed),
            tasks.Count(t => t.Status is not (WorkTaskStatus.Completed or WorkTaskStatus.Rejected)),
            tasks.Count(t => t.Late),
            top.Cost);
    }

    private static string Missing(BomNode node, BranchReportItem item, BomTree tree)
    {
        var parts = new List<string>();
        if (node.Decision is null)
        {
            parts.Add("لم يُحدَّد قرار التوريد (تصنيع، شراء أو تجميع)");
        }
        else if (node.Decision == SourcingDecision.Buy)
        {
            parts.Add(item.Purchase is null ? "لا يوجد طلب شراء" : $"بانتظار مرحلة: {item.Purchase.Stage}");
        }
        else if (item.Operations is { } ops)
        {
            if (ops.Total - ops.Done > 0)
            {
                parts.Add($"عمليات متبقية: {ops.Total - ops.Done}");
            }
        }
        else if (tree.Children(node.Id).Count == 0)
        {
            parts.Add("لا توجد عمليات تصنيع");
        }

        if (item.Tasks.Late > 0)
        {
            parts.Add($"مهام متأخرة: {item.Tasks.Late}");
        }

        if (item.Tasks.Open - item.Tasks.Late > 0)
        {
            parts.Add($"مهام مفتوحة: {item.Tasks.Open - item.Tasks.Late}");
        }

        return parts.Count == 0 ? "بانتظار اكتمال المكوّنات الفرعية" : string.Join(" · ", parts);
    }

    private static bool IsOpen(WorkTask task) => task.Status is not (WorkTaskStatus.Completed or WorkTaskStatus.Rejected);

    private static bool IsLate(WorkTask task, DateOnly today) => IsOpen(task) && task.EndDate < today;

    private static string TaskTitle(WorkTask task) => task.Kind switch
    {
        WorkTaskKind.Purchase => $"شراء — {(task.PurchaseStage is { } stage ? PurchaseLabels.Stage(stage) : "متابعة الشراء")}",
        WorkTaskKind.Operation => "عملية تصنيع",
        _ => string.IsNullOrEmpty(task.Title) ? "مهمة" : task.Title,
    };

    private static string Suppliers(BranchReportInput input, PurchaseRequest request)
    {
        var ids = request.Awards.Count > 0 ? request.Awards.Select(a => a.SupplierId) : request.SupplierId is { } one ? [one] : [];
        return string.Join("، ", ids.Distinct().Select(id => input.SupplierNames.GetValueOrDefault(id)).OfType<string>());
    }
}
