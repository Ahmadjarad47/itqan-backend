using Erp101.Application.Abstractions.Authentication;
using Erp101.Domain.People;

namespace Erp101.Infrastructure.Realtime;

/// <summary>The SignalR groups of the live hub (spec 09, L3): who hears about what.</summary>
public static class LiveGroups
{
    public const string Projects = "projects";
    public const string Production = "production";
    public const string Inventory = "inventory";
    public const string Procurement = "procurement";
    public const string Tasks = "tasks";
    public const string CustomFields = "custom-fields";
    public const string Directory = "directory";

    public static string User(Guid employeeId) => $"user:{employeeId}";

    /// <summary>Joined only with tasks.own: where the signals about tasks assigned to the employee go.</summary>
    public static string TaskAssignee(Guid employeeId) => $"task-assignee:{employeeId}";

    /// <summary>Joined only with tasks.manage: where the signals about tasks the employee created go.</summary>
    public static string TaskCreator(Guid employeeId) => $"task-creator:{employeeId}";

    /// <summary>The groups a signed-in employee joins when connecting: their own, the open ones, and one per area they may view.</summary>
    public static IReadOnlyList<string> For(UserAccess access)
    {
        var groups = new List<string> { User(access.EmployeeId), CustomFields, Directory };
        void Add(string permission, string group)
        {
            if (access.Has(permission))
            {
                groups.Add(group);
            }
        }

        Add(Permissions.ProjectsView, Projects);
        Add(Permissions.ProductionView, Production);
        Add(Permissions.InventoryView, Inventory);
        Add(Permissions.ProcurementView, Procurement);
        Add(Permissions.TasksManage, Tasks);
        Add(Permissions.TasksManage, TaskCreator(access.EmployeeId));
        Add(Permissions.TasksOwn, TaskAssignee(access.EmployeeId));
        Add(Permissions.TasksManage, TaskAssignee(access.EmployeeId)); // a manager may be assigned a task too
        return groups;
    }
}
