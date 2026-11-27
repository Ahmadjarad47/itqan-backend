using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Domain.Files;
using Erp101.Application.Abstractions.Data;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Tasks.Tasks.Common;

/// <summary>
/// T11: deleting components, a project, operations or a purchase request deletes the tasks that point at them, row by row (so each
/// reaches audit_log); their progress, history and chat go with them through the database cascade. The caller saves.
/// </summary>
internal static class TaskCleanup
{
    public static async Task RemoveForAsync(
        IApplicationDbContext db,
        IReadOnlyCollection<Guid> nodeIds,
        Guid? projectId,
        IReadOnlyCollection<Guid> operationIds,
        IReadOnlyCollection<Guid> purchaseIds,
        CancellationToken cancellationToken)
    {
        var tasks = await db.Tasks
            .Where(t => (t.NodeId != null && nodeIds.Contains(t.NodeId.Value))
                || (projectId != null && t.ProjectId == projectId)
                || (t.OperationId != null && operationIds.Contains(t.OperationId.Value))
                || (t.PurchaseId != null && purchaseIds.Contains(t.PurchaseId.Value)))
            .ToListAsync(cancellationToken);
        await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.Task, [.. tasks.Select(t => t.Id)], cancellationToken); // spec 09, A4
        db.Tasks.RemoveRange(tasks);
    }
}
