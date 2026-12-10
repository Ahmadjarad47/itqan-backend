using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Erp101.Domain.Files;
using Erp101.Domain.Inventory;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;
using Erp101.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;

namespace Erp101.Infrastructure.Realtime;

/// <summary>
/// L2: after a save commits, tells the interested clients which records changed. Raised from the save itself so no change is forgotten;
/// a failure to publish is logged and never fails the save. A client may hear of the same change twice (it is in two groups): refetching
/// is idempotent.
/// </summary>
public sealed class LiveChangesInterceptor(IHubContext<LiveHub> hub, ILogger<LiveChangesInterceptor> logger)
    : AfterCommitInterceptor<LiveChange>
{
    protected override IEnumerable<LiveChange> Collect(DbContext context) =>
        context.ChangeTracker.Entries().Select(Describe).OfType<LiveChange>().ToList();

    private static LiveChange? Describe(EntityEntry entry)
    {
        var action = entry.State switch
        {
            EntityState.Added => "created",
            EntityState.Modified => entry.Entity is Entity { IsDeleted: true } && entry.Property(nameof(Entity.IsDeleted)).OriginalValue is false
                ? "deleted"
                : "updated",
            EntityState.Deleted => "deleted",
            _ => null,
        };
        if (action is null)
        {
            return null;
        }

        LiveChange Of(string entity, Guid id, string topic, params string[] groups) => new(topic, entity, id, action, groups, null);

        return entry.Entity switch
        {
            BomNode e => Of("bom-node", e.Id, LiveGroups.Projects, LiveGroups.Projects),
            Domain.Organization.Project e => Of("project", e.Id, LiveGroups.Projects, LiveGroups.Projects),
            Domain.Organization.Program e => Of("program", e.Id, LiveGroups.Projects, LiveGroups.Projects),
            Domain.Organization.ProjectModel e => Of("project-model", e.Id, LiveGroups.Projects, LiveGroups.Projects),
            RoutingOperation e => Of("operation", e.Id, LiveGroups.Production, LiveGroups.Production),
            Workstation e => Of("workstation", e.Id, LiveGroups.Production, LiveGroups.Production),
            Material e => Of("material", e.Id, LiveGroups.Inventory, LiveGroups.Inventory),
            Warehouse e => Of("warehouse", e.Id, LiveGroups.Inventory, LiveGroups.Inventory),
            StockMovement e => Of("stock-movement", e.Id, LiveGroups.Inventory, LiveGroups.Inventory),
            Requisition e => Of("requisition", e.Id, LiveGroups.Inventory, LiveGroups.Inventory),
            CatalogOption e => Of("catalog-option", e.Id, LiveGroups.Inventory, LiveGroups.Inventory),
            Supplier e => Of("supplier", e.Id, LiveGroups.Procurement, LiveGroups.Procurement),
            PurchaseRequest e => Of("purchase", e.Id, LiveGroups.Procurement, LiveGroups.Procurement),
            WorkTask e => Of(
                "task", e.Id, LiveGroups.Tasks,
                [LiveGroups.Tasks, LiveGroups.TaskAssignee(e.AssigneeId), .. e.CreatedById is { } creator ? new[] { LiveGroups.TaskCreator(creator) } : []]),
            TaskMessage e => new LiveChange(LiveGroups.Tasks, "task-message", e.Id, action, [LiveGroups.Tasks], e.TaskId),
            Attachment e => AttachmentChange(e, action),
            Folder e => Of("folder", e.Id, LiveGroups.Projects, LiveGroups.Projects), // spec 18, D9
            FieldDefinition e => Of("field-definition", e.Id, LiveGroups.CustomFields, LiveGroups.CustomFields),
            Employee e => Of("employee", e.Id, LiveGroups.Directory, LiveGroups.Directory),
            Department e => Of("department", e.Id, LiveGroups.Directory, LiveGroups.Directory),
            Role e => Of("role", e.Id, LiveGroups.Directory, LiveGroups.Directory),
            _ => null,
        };
    }

    /// <summary>L4: an attachment goes to the area of its owner; a task's goes to its two people (looked up when publishing).</summary>
    private static LiveChange AttachmentChange(Attachment a, string action)
    {
        var (topic, group) = a.OwnerType switch
        {
            AttachmentOwnerType.BomNode => (LiveGroups.Projects, LiveGroups.Projects),
            AttachmentOwnerType.Material or AttachmentOwnerType.StockMovement => (LiveGroups.Inventory, LiveGroups.Inventory),
            AttachmentOwnerType.Purchase => (LiveGroups.Procurement, LiveGroups.Procurement),
            _ => (LiveGroups.Tasks, LiveGroups.Tasks),
        };
        return new LiveChange(topic, "attachment", a.Id, action, [group], a.OwnerType == AttachmentOwnerType.Task ? a.OwnerId : null);
    }

    protected override async Task RunAsync(DbContext context, IReadOnlyList<LiveChange> work, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var change in work)
            {
                var groups = change.Groups.ToList();
                if (change.TaskId is { } taskId)
                {
                    var people = await context.Set<WorkTask>().AsNoTracking()
                        .Where(t => t.Id == taskId)
                        .Select(t => new { t.AssigneeId, t.CreatedById })
                        .SingleOrDefaultAsync(cancellationToken);
                    if (people is not null)
                    {
                        groups.Add(LiveGroups.TaskAssignee(people.AssigneeId));
                        if (people.CreatedById is { } creator)
                        {
                            groups.Add(LiveGroups.TaskCreator(creator));
                        }
                    }
                }

                await hub.Clients.Groups(groups.Distinct().ToList()).SendAsync(LiveHub.ChangedEvent, new LiveMessage(change.Topic, change.Entity, change.Id, change.Action), cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not publish live changes");
        }
    }
}
