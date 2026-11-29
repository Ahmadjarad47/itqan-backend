using Erp101.Application.Abstractions.Authentication;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.Attachments.Common;

/// <summary>Who may see, upload and delete the files of each kind of owner, and whether the owner exists (spec 09 §3, A3).</summary>
internal static class AttachmentAccess
{
    /// <summary>The permission to see and download files of this owner kind; null for tasks (their assignee or a manager).</summary>
    public static string? ViewPermission(AttachmentOwnerType type) => type switch
    {
        AttachmentOwnerType.BomNode => Permissions.ProjectsView,
        AttachmentOwnerType.Material or AttachmentOwnerType.StockMovement => Permissions.InventoryView,
        AttachmentOwnerType.Purchase => Permissions.ProcurementView,
        _ => null,
    };

    /// <summary>The permission to upload and delete files of this owner kind; null for tasks.</summary>
    public static string? EditPermission(AttachmentOwnerType type) => type switch
    {
        AttachmentOwnerType.BomNode => Permissions.BomEdit,
        AttachmentOwnerType.Material or AttachmentOwnerType.StockMovement => Permissions.InventoryManage,
        AttachmentOwnerType.Purchase => Permissions.ProcurementManage,
        _ => null,
    };

    /// <summary>
    /// 403 <c>File.Forbidden</c> unless the caller holds the owner kind's permission (<paramref name="edit"/> chooses upload and delete over see
    /// and download); for a task, unless the caller is its assignee or holds <c>tasks.manage</c> (404 when the task is gone). Returns the caller's id.
    /// </summary>
    public static async Task<Result<Guid>> RequireAsync(
        IApplicationDbContext db, IUserContext user, IAccessService access, AttachmentOwnerType type, Guid ownerId, bool edit, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } id)
        {
            return Error.Unauthorized("Auth.Required", "سجّل الدخول أولاً.");
        }

        var current = await access.GetAsync(id, cancellationToken);
        if (type == AttachmentOwnerType.Task)
        {
            // The same permission as the task and chat endpoints: tasks.manage, or tasks.own and the task is theirs.
            var manager = current?.Has(Permissions.TasksManage) == true;
            if (!manager && current?.Has(Permissions.TasksOwn) != true)
            {
                return FileErrors.Forbidden;
            }

            var caller = new TaskCaller(id, manager);
            var assignee = await db.Tasks.AsNoTracking().Where(t => t.Id == ownerId).Select(t => (Guid?)t.AssigneeId).SingleOrDefaultAsync(cancellationToken);
            return assignee is null ? FileErrors.OwnerNotFound : caller.CanRead(assignee.Value) ? id : FileErrors.Forbidden;
        }

        var permission = edit ? EditPermission(type)! : ViewPermission(type)!;
        return current?.Has(permission) == true ? id : FileErrors.Forbidden;
    }

    public static async Task<bool> OwnerExistsAsync(IApplicationDbContext db, AttachmentOwnerType type, Guid ownerId, CancellationToken cancellationToken) => type switch
    {
        AttachmentOwnerType.BomNode => await db.BomNodes.AnyAsync(n => n.Id == ownerId, cancellationToken),
        AttachmentOwnerType.Material => await db.Materials.AnyAsync(m => m.Id == ownerId, cancellationToken),
        AttachmentOwnerType.Purchase => await db.PurchaseRequests.AnyAsync(p => p.Id == ownerId, cancellationToken),
        AttachmentOwnerType.StockMovement => await db.StockMovements.AnyAsync(m => m.Id == ownerId, cancellationToken),
        _ => await db.Tasks.AnyAsync(t => t.Id == ownerId, cancellationToken),
    };
}
