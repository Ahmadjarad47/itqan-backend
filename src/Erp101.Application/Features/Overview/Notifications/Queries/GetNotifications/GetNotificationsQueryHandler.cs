using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Common;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Overview.Notifications.Queries.GetNotifications;

internal sealed class GetNotificationsQueryHandler(IApplicationDbContext db, TimeProvider time, IUserContext user, IAccessService access)
    : IQueryHandler<GetNotificationsQuery, NotificationsResponse>
{
    private const int PerKind = 10;

    public async ValueTask<Result<NotificationsResponse>> Handle(GetNotificationsQuery query, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } me)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        var caller = await access.GetAsync(me, cancellationToken);
        bool Sees(string permission) => caller?.Has(permission) ?? false;
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);

        var parts = new List<(int Total, IReadOnlyList<Notification> Items)>
        {
            await TasksAsync(me, Sees(Permissions.TasksOwn), Sees(Permissions.TasksManage), cancellationToken),
        };
        if (Sees(Permissions.ProcurementView))
        {
            parts.Add(await QualityAsync(cancellationToken));
            parts.Add(await LatePurchasesAsync(today, cancellationToken));
        }

        if (Sees(Permissions.ProductionView))
        {
            parts.Add(await LateOperationsAsync(today, cancellationToken));
        }

        if (Sees(Permissions.InventoryView))
        {
            parts.Add(await LowStockAsync(cancellationToken));
        }

        return new NotificationsResponse(parts.Sum(p => p.Total), [.. parts.SelectMany(p => p.Items).OrderBy(n => n.Kind)]);
    }

    /// <summary>How many match, and the first of them.</summary>
    private static async Task<(int Total, List<T> First)> TakeAsync<T>(IOrderedQueryable<T> matching, CancellationToken cancellationToken) =>
        (await matching.CountAsync(cancellationToken), await matching.Take(PerKind).ToListAsync(cancellationToken));

    private async Task<(int, IReadOnlyList<Notification>)> TasksAsync(Guid me, bool own, bool manages, CancellationToken cancellationToken)
    {
        var current = db.Tasks.AsNoTracking().Where(t => !t.Archived);
        (int Total, List<WorkTask> First) fresh = own
            ? await TakeAsync(
                current.Where(t => t.AssigneeId == me && t.Status == WorkTaskStatus.Sent && !t.SeenByAssignee)
                    .OrderByDescending(t => t.CreatedAt),
                cancellationToken)
            : (0, []);
        (int Total, List<WorkTask> First) rejected = manages
            ? await TakeAsync(
                current.Where(t => t.Status == WorkTaskStatus.Rejected).OrderByDescending(t => t.CreatedAt), cancellationToken)
            : (0, []);

        // Unread chat messages, for the assignee and for the manager who follows the task.
        var unread = await (
                from m in db.TaskMessages.AsNoTracking()
                join t in current on m.TaskId equals t.Id
                where (t.AssigneeId == me || t.CreatedById == me) && m.AuthorId != me
                      && !db.TaskChatReads.Any(r => r.TaskId == m.TaskId && r.EmployeeId == me && r.ReadAt >= m.At)
                group m by m.TaskId into g
                select new { TaskId = g.Key, Count = g.Count(), Latest = g.Max(x => x.At) })
            .ToListAsync(cancellationToken);
        var chatted = unread.OrderByDescending(c => c.Latest).Take(PerKind).ToList();
        var chatIds = chatted.Select(c => c.TaskId).ToList();
        var chatTasks = await db.Tasks.AsNoTracking().Where(t => chatIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, cancellationToken);
        var lastTexts = (await db.TaskMessages.AsNoTracking()
                .Where(m => chatIds.Contains(m.TaskId) && m.AuthorId != me)
                .Select(m => new { m.TaskId, m.At, m.Text })
                .ToListAsync(cancellationToken))
            .GroupBy(m => m.TaskId)
            .ToDictionary(g => g.Key, g => g.MaxBy(m => m.At)!.Text);

        var lookups = await TaskLookups.LoadAsync(db, [.. fresh.First.Concat(chatTasks.Values)], me, cancellationToken);
        var items = new List<Notification>();
        items.AddRange(fresh.First.Select(t => new Notification(
            NotificationKind.TaskNew, t.Id, t.Id, $"مهمة جديدة {t.Number}", $"{lookups.Title(t)} — {lookups.Context(t)}")));
        items.AddRange(chatted.Select(c =>
        {
            var task = chatTasks[c.TaskId];
            return new Notification(
                task.AssigneeId == me ? NotificationKind.ChatMine : NotificationKind.ChatManaged,
                task.Id, task.Id, $"{c.Count} رسائل جديدة — {task.Number}", lastTexts.GetValueOrDefault(task.Id, string.Empty));
        }));
        items.AddRange(rejected.First.Select(t => new Notification(
            NotificationKind.TaskRejected, t.Id, t.Id, $"مهمة مُعادة {t.Number}",
            string.IsNullOrEmpty(t.RejectNote) ? "أعاد الموظف المهمة للمراجعة" : t.RejectNote)));

        return (fresh.Total + unread.Count + rejected.Total, items);
    }

    private async Task<(int, IReadOnlyList<Notification>)> QualityAsync(CancellationToken cancellationToken)
    {
        var (total, first) = await TakeAsync(
            db.PurchaseRequests.AsNoTracking()
                .Where(p => p.QualityResult == QualityResult.Failed
                    && !p.Stages.Any(s => s.Key == PurchaseStageKey.WarehouseReceipt && s.Done))
                .OrderByDescending(p => p.CreatedAt),
            cancellationToken);
        return (total,
        [
            .. first.Select(p => new Notification(
                NotificationKind.PurchaseQuality, p.Id, p.Id, $"رفض جودة {p.Number}",
                string.IsNullOrEmpty(p.CorrectiveAction) ? p.Title : p.CorrectiveAction)),
        ]);
    }

    private async Task<(int, IReadOnlyList<Notification>)> LatePurchasesAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var (total, first) = await TakeAsync(
            db.PurchaseRequests.AsNoTracking().InState(PurchaseState.Late, today).OrderBy(p => p.RevisedEta ?? p.Eta).ThenBy(p => p.Number),
            cancellationToken);
        return (total,
        [
            .. first.Select(p => new Notification(
                NotificationKind.PurchaseLate, p.Id, p.Id, $"تأخر توريد {p.Number}",
                $"{p.Title} — موعد التوريد {((p.RevisedEta ?? p.Eta) is { } eta ? ArabicDates.Format(eta) : "—")}")),
        ]);
    }

    private async Task<(int, IReadOnlyList<Notification>)> LateOperationsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var (total, first) = await TakeAsync(
            db.Operations.AsNoTracking().Where(o => !o.Completed && o.LatestFinish < today).OrderBy(o => o.LatestFinish).ThenBy(o => o.Id),
            cancellationToken);
        var nodeIds = first.Select(o => o.NodeId).Distinct().ToList();
        var names = await db.BomNodes.AsNoTracking().Where(n => nodeIds.Contains(n.Id))
            .ToDictionaryAsync(n => n.Id, n => n.Name, cancellationToken);
        return (total,
        [
            .. first.Select(o => new Notification(
                NotificationKind.OperationLate, o.Id, o.NodeId, $"عملية متأخرة: {o.Name}", names.GetValueOrDefault(o.NodeId, string.Empty))),
        ]);
    }

    private async Task<(int, IReadOnlyList<Notification>)> LowStockAsync(CancellationToken cancellationToken)
    {
        var (total, first) = await TakeAsync(
            db.Materials.AsNoTracking()
                .Where(m => m.MinStock > 0 && m.Locations.Sum(l => l.Quantity) < m.MinStock)
                .OrderBy(m => m.Code),
            cancellationToken);
        return (total,
        [
            .. first.Select(m => new Notification(NotificationKind.StockLow, m.Id, m.Id, "مخزون تحت الحد الأدنى", m.Name)),
        ]);
    }
}
