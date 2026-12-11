using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Files;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Commands.DeleteProject;

/// <summary>
/// Models, units, the product tree (spec 03, B11) and its routes (spec 04, R12) are loaded and removed explicitly
/// (not left to the database cascade) so every deleted row is written to audit_log. Later parts add their own data.
/// </summary>
/// <remarks>Takes the project's tree lock (BomTreeLock) first, so a component being added meanwhile is either deleted with the rest or
/// refused, never left behind under a deleted project.</remarks>
internal sealed class DeleteProjectCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks) : ICommandHandler<DeleteProjectCommand>
{
    public async ValueTask<Result> Handle(DeleteProjectCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result> RunAsync(DeleteProjectCommand command, CancellationToken cancellationToken)
    {
        await BomTreeLock.LockProjectAsync(locks, command.Id, cancellationToken);
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == command.Id, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (!project.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var deletable = project.EnsureDeletable(); // P6
        if (deletable.IsFailure)
        {
            return deletable;
        }

        if (await db.ProductionOrders.AnyAsync(o => o.ProjectId == project.Id && o.Status != ProductionOrderStatus.Cancelled, cancellationToken))
        {
            return ProjectErrors.HasOrders; // spec 13, C27
        }

        foreach (var copy in await db.Projects.Where(p => p.SourceProjectId == project.Id).ToListAsync(cancellationToken))
        {
            copy.ClearSource(); // spec 19, T6: soft delete never fires the foreign key's SET NULL
        }

        var models = await db.ProjectModels.Include(m => m.Units).Where(m => m.ProjectId == project.Id).ToListAsync(cancellationToken);
        var nodes = await db.BomNodes.Where(n => n.ProjectId == project.Id).ToListAsync(cancellationToken);
        db.ProjectModels.RemoveRange(models);
        await RoutingCleanup.RemoveForNodesAsync(db, [.. nodes.Select(n => n.Id)], cancellationToken);
        await VersioningCleanup.RemoveForNodesAsync(db, [.. nodes.Select(n => n.Id)], cancellationToken); // spec 13
        await ComponentPurchases.RemoveForAsync(db, [.. nodes.Select(n => n.Id)], project.Id, cancellationToken); // spec 06, R12
        await TaskCleanup.RemoveForAsync(db, [.. nodes.Select(n => n.Id)], project.Id, [], [], cancellationToken); // spec 07, T11
        await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.BomNode, [.. nodes.Select(n => n.Id)], cancellationToken); // spec 09, A4
        await FolderCleanup.RemoveForAsync(db, AttachmentOwnerType.BomNode, [.. nodes.Select(n => n.Id)], cancellationToken); // spec 18, D7
        db.BomNodes.RemoveRange(nodes);
        db.Projects.Remove(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
