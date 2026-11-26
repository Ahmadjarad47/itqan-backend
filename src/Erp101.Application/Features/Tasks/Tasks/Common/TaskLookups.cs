using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>
/// The names and labels the task responses show (employees, departments, component, project, operation, purchase request) and the
/// caller's unread counts, read once for a whole set of tasks.
/// </summary>
internal sealed class TaskLookups
{
    private const string Standalone = "مهمة مستقلة — غير تابعة لمشروع";

    private readonly Dictionary<Guid, string> _employees;
    private readonly Dictionary<Guid, string> _departments;
    private readonly Dictionary<Guid, (string Code, string Name)> _nodes;
    private readonly Dictionary<Guid, string> _projects;
    private readonly Dictionary<Guid, (int Sequence, string Name)> _operations;
    private readonly Dictionary<Guid, string> _purchases;
    private readonly Dictionary<Guid, int> _unread;

    private TaskLookups(
        Dictionary<Guid, string> employees, Dictionary<Guid, string> departments, Dictionary<Guid, (string, string)> nodes, Dictionary<Guid, string> projects,
        Dictionary<Guid, (int, string)> operations, Dictionary<Guid, string> purchases, Dictionary<Guid, int> unread)
    {
        _employees = employees;
        _departments = departments;
        _nodes = nodes;
        _projects = projects;
        _operations = operations;
        _purchases = purchases;
        _unread = unread;
    }

    public static async Task<TaskLookups> LoadAsync(
        IApplicationDbContext db, IReadOnlyCollection<WorkTask> tasks, Guid callerId, CancellationToken cancellationToken)
    {
        var taskIds = tasks.Select(t => t.Id).ToList();
        var people = tasks
            .SelectMany(t => new[] { t.AssigneeId, t.CreatedById ?? Guid.Empty }.Concat(t.History.Select(e => e.ById ?? Guid.Empty)))
            .Where(id => id != Guid.Empty).Distinct().ToList();
        var departmentIds = tasks.Select(t => t.DepartmentId).Distinct().ToList();
        var nodeIds = tasks.Where(t => t.NodeId != null).Select(t => t.NodeId!.Value).Distinct().ToList();
        var projectIds = tasks.Where(t => t.ProjectId != null).Select(t => t.ProjectId!.Value).Distinct().ToList();
        var operationIds = tasks.Where(t => t.OperationId != null).Select(t => t.OperationId!.Value).Distinct().ToList();
        var purchaseIds = tasks.Where(t => t.PurchaseId != null).Select(t => t.PurchaseId!.Value).Distinct().ToList();

        var employees = await db.Employees.AsNoTracking().Where(e => people.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e.Name, cancellationToken);
        var departments = await db.Departments.AsNoTracking().Where(d => departmentIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var nodes = await db.BomNodes.AsNoTracking().Where(n => nodeIds.Contains(n.Id)).ToDictionaryAsync(n => n.Id, n => (n.Code, n.Name), cancellationToken);
        var projects = await db.Projects.AsNoTracking().Where(p => projectIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Code, cancellationToken);
        var operations = await db.Operations.AsNoTracking().Where(o => operationIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => (o.Sequence, o.Name), cancellationToken);
        var purchases = await db.PurchaseRequests.AsNoTracking().Where(p => purchaseIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Number, cancellationToken);

        // T9: the others' messages after the caller's own read marker (all of them when there is none).
        var unread = await (
                from m in db.TaskMessages.AsNoTracking()
                where taskIds.Contains(m.TaskId) && m.AuthorId != callerId
                join r in db.TaskChatReads.AsNoTracking().Where(r => r.EmployeeId == callerId) on m.TaskId equals r.TaskId into reads
                from r in reads.DefaultIfEmpty()
                where r == null || m.At > r.ReadAt
                group m by m.TaskId into g
                select new { TaskId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TaskId, x => x.Count, cancellationToken);

        return new TaskLookups(employees, departments, nodes, projects, operations, purchases, unread);
    }

    public string? Employee(Guid? id) => id is { } key ? _employees.GetValueOrDefault(key) : null;

    public string Department(Guid id) => _departments.GetValueOrDefault(id, string.Empty);

    public string? ProjectCode(Guid? id) => id is { } key ? _projects.GetValueOrDefault(key) : null;

    public (string Code, string Name)? Node(Guid? id) => id is { } key && _nodes.TryGetValue(key, out var node) ? node : null;

    public int? OperationSequence(Guid? id) => id is { } key && _operations.TryGetValue(key, out var operation) ? operation.Sequence : null;

    public string? PurchaseNumber(Guid? id) => id is { } key ? _purchases.GetValueOrDefault(key) : null;

    public int Unread(Guid taskId) => _unread.GetValueOrDefault(taskId);

    /// <summary>The display title: the operation's sequence and name, the purchase stage, or the custom title.</summary>
    public string Title(WorkTask task) => task.Kind switch
    {
        WorkTaskKind.Operation when task.OperationId is { } id && _operations.TryGetValue(id, out var operation) => $"{operation.Sequence} — {operation.Name}",
        WorkTaskKind.Purchase => $"شراء — {(task.PurchaseStage is { } stage ? PurchaseLabels.Stage(stage) : "متابعة الشراء")}",
        _ => string.IsNullOrEmpty(task.Title) ? "مهمة" : task.Title,
    };

    /// <summary>Component and project code, the project code alone, or "standalone".</summary>
    public string Context(WorkTask task)
    {
        var project = ProjectCode(task.ProjectId);
        return Node(task.NodeId) is { } node ? $"{node.Name}{(project is null ? string.Empty : " · " + project)}" : project ?? Standalone;
    }
}
