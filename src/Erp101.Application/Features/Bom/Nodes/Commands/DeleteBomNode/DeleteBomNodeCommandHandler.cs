using Erp101.Application.Features.Files.Attachments.Common;
using Erp101.Application.Features.Files.Folders.Common;
using Erp101.Domain.Files;
using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Application.Features.Bom.Versioning.Common;
using Erp101.Application.Features.Procurement.Purchases.Common;
using Erp101.Application.Features.Production.Operations.Common;
using Erp101.Application.Features.Tasks.Tasks.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.DeleteBomNode;

/// <summary>
/// The subtree and its routes (spec 04, R12) are removed row by row (not left to the database cascade) so every
/// deleted row is written to audit_log. Later parts add their own data to this (tasks, purchase requests).
/// </summary>
/// <remarks>The project's tree lock (<see cref="BomTreeLock"/>) is taken before the subtree is read, so a component being added under it
/// either is already saved (and deleted with the rest) or waits and then finds its parent gone.</remarks>
internal sealed class DeleteBomNodeCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IDbLocks locks)
    : ICommandHandler<DeleteBomNodeCommand, DeleteBomNodeResponse>
{
    public async ValueTask<Result<DeleteBomNodeResponse>> Handle(DeleteBomNodeCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.InTransactionAsync(token => RunAsync(command, token), cancellationToken);

    private async Task<Result<DeleteBomNodeResponse>> RunAsync(DeleteBomNodeCommand command, CancellationToken cancellationToken)
    {
        if (!await BomTreeLock.LockForNodeAsync(db, locks, command.Id, cancellationToken))
        {
            return BomNodeErrors.NotFound;
        }

        var (node, tree) = await BomNodeLoader.LoadWithTreeAsync(db, command.Id, forChange: true, cancellationToken);
        if (node is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (!node.HasVersion(command.ExpectedVersion))
        {
            return Error.StaleVersion;
        }

        var deletable = node.EnsureDeletable(); // B2
        if (deletable.IsFailure)
        {
            return deletable.Error;
        }

        var removed = tree.Descendants(node.Id).Append(node).ToList(); // B3
        await RoutingCleanup.RemoveForNodesAsync(db, [.. removed.Select(n => n.Id)], cancellationToken);
        await VersioningCleanup.RemoveForNodesAsync(db, [.. removed.Select(n => n.Id)], cancellationToken); // spec 13
        await ComponentPurchases.RemoveForAsync(db, [.. removed.Select(n => n.Id)], projectId: null, cancellationToken); // spec 06, R12
        await TaskCleanup.RemoveForAsync(db, [.. removed.Select(n => n.Id)], projectId: null, [], [], cancellationToken); // spec 07, T11
        await AttachmentCleanup.RemoveForAsync(db, AttachmentOwnerType.BomNode, [.. removed.Select(n => n.Id)], cancellationToken); // spec 09, A4
        await FolderCleanup.RemoveForAsync(db, AttachmentOwnerType.BomNode, [.. removed.Select(n => n.Id)], cancellationToken); // spec 18, D7
        db.BomNodes.RemoveRange(removed);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DeleteBomNodeResponse(node.ParentId!.Value, removed.Count);
    }
}
