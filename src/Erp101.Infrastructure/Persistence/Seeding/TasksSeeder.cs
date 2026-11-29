using Erp101.Domain.Procurement;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp101.Infrastructure.Persistence.Seeding;

/// <summary>
/// Spec 07 §6. Development only (<c>Seed:Demo</c>), after the people, trees, routes and purchase requests exist: the demo tasks at
/// their statuses, replayed through the task's own rules, with progress and chat. Seeded completions do not complete operations.
/// Added only when there are no tasks.
/// </summary>
public static class TasksSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Demo"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await db.Tasks.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var nodes = await db.BomNodes.AsNoTracking().Where(n => n.ParentId != null).ToDictionaryAsync(n => n.Code, cancellationToken);
        var operations = await db.Operations.AsNoTracking().ToDictionaryAsync(o => (o.NodeId, o.Sequence), o => o.Id, cancellationToken);
        var purchases = await db.PurchaseRequests.AsNoTracking().Where(p => p.NodeId != null).ToDictionaryAsync(p => p.NodeId!.Value, p => p.Id, cancellationToken);
        if (nodes.Count == 0)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var index = 0;
        string NextNumber() => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"TSK-{today.Year}-{++index:D3}");
        Guid NextId() => new($"01970000-0000-7000-800e-{index + 1:x12}");

        foreach (var spec in DemoTasks.Operations)
        {
            if (!nodes.TryGetValue(spec.Code, out var node) || !operations.TryGetValue((node.Id, spec.Sequence), out var operationId))
            {
                continue;
            }

            var start = today.AddDays(spec.Start);
            var plan = new TaskPlan(
                WorkTaskKind.Operation, node.ProjectId, node.Id, operationId, null, null, string.Empty, string.Empty,
                DepartmentId(spec.Department), EmployeeId(spec.Assignee), start, start.AddDays(spec.Days - 1), spec.Notes, spec.Target);
            AddTask(db, NextId(), NextNumber(), plan, start, spec);
        }

        if (nodes.TryGetValue(DemoTasks.PurchaseComponent, out var purchaseNode) && purchases.TryGetValue(purchaseNode.Id, out var purchaseId))
        {
            var start = today.AddDays(-2);
            var plan = new TaskPlan(
                WorkTaskKind.Purchase, purchaseNode.ProjectId, purchaseNode.Id, null, purchaseId, PurchaseStageKey.RfqSent, string.Empty,
                DemoTasks.PurchaseDescription, DepartmentId("d-procurement"), EmployeeId("u-buyer"), start, start.AddDays(4), string.Empty, 1);
            AddTask(db, NextId(), NextNumber(), plan, start, new DemoTasks.Spec(string.Empty, 0, string.Empty, string.Empty, 0, 0, WorkTaskStatus.Active, 1, Chat: DemoTasks.PurchaseChat));
        }

        var standaloneStart = today.AddDays(-1);
        var custom = new TaskPlan(
            WorkTaskKind.Custom, null, null, null, null, null, DemoTasks.CustomTitle, DemoTasks.CustomDescription,
            DepartmentId("d-welding"), EmployeeId("e-4"), standaloneStart, standaloneStart.AddDays(2), string.Empty, 1);
        AddTask(db, NextId(), NextNumber(), custom, standaloneStart, new DemoTasks.Spec(string.Empty, 0, string.Empty, string.Empty, 0, 0, WorkTaskStatus.Sent, 1, Seen: false));

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Creates the task as the manager sent it the day before <paramref name="start"/> and replays it to the demo status.</summary>
    private static void AddTask(ApplicationDbContext db, Guid id, string number, TaskPlan plan, DateOnly start, DemoTasks.Spec spec)
    {
        var manager = EmployeeId("u-pm");
        var assignee = plan.AssigneeId;
        var task = WorkTask.Create(number, plan, manager, At(start.AddDays(-1), 8, 30), id).Value;

        if (spec.Status != WorkTaskStatus.Sent)
        {
            if (spec.Status == WorkTaskStatus.Rejected)
            {
                task.Return(TaskRejectReason.Department, DemoTasks.ReturnedNote, assignee, At(start, 8, 0));
            }
            else
            {
                task.Accept(assignee, At(start, 8, 0));
            }
        }

        if (spec.Status is WorkTaskStatus.Active or WorkTaskStatus.Completed)
        {
            task.Start(assignee, At(start, 9, 0));
            var quantities = spec.Progress ?? [];
            for (var i = 0; i < quantities.Length; i++)
            {
                task.LogProgress(quantities[i], true, i == 0 ? "تم إنجاز الدفعة الأولى" : string.Empty, At(start.AddDays(i + 1), 14, 0));
            }
        }

        if (spec.Status == WorkTaskStatus.Completed)
        {
            task.Complete(assignee, At(start.AddDays(spec.Days - 1), 15, 0));
        }

        if (spec.Seen && spec.Status == WorkTaskStatus.Sent)
        {
            task.MarkSeen(); // the other statuses were seen when the assignee acted
        }

        if (spec.Archived)
        {
            task.SetArchived(true);
        }

        db.Tasks.Add(task);
        var chat = spec.Chat ?? [];
        for (var i = 0; i < chat.Length; i++)
        {
            var at = At(start.AddDays(Math.Min(i, 2)), 9 + i, 15);
            db.TaskMessages.Add(TaskMessage.Post(task.Id, EmployeeId(chat[i].Author), at, chat[i].Text).Value);
        }
    }

    private static DateTimeOffset At(DateOnly date, int hour, int minute) =>
        new(date.Year, date.Month, date.Day, hour, minute, 0, TimeSpan.Zero);

    private static Guid DepartmentId(string key) => new($"01970000-0000-7000-8001-00000000000{DemoTasks.Departments[key]}");

    private static Guid EmployeeId(string login) => new($"01970000-0000-7000-8002-0000000000{DemoTasks.Employees[login]}");
}
