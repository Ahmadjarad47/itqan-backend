using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.DeleteBomNode;

/// <summary>
/// The subtree is removed node by node (not left to the database cascade) so every deleted row is written to
/// audit_log. Later parts add their own data to this (routings, tasks, purchase requests).
/// </summary>
internal sealed class DeleteBomNodeCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteBomNodeCommand, DeleteBomNodeResponse>
{
    public async ValueTask<Result<DeleteBomNodeResponse>> Handle(DeleteBomNodeCommand command, CancellationToken cancellationToken)
    {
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
        db.BomNodes.RemoveRange(removed);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new DeleteBomNodeResponse(node.ParentId!.Value, removed.Count);
    }
}
