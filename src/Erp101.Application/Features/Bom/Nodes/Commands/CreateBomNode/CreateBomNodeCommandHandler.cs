using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.CreateBomNode;

/// <summary>
/// The parent itself does not change, so no If-Match is needed. Two people adding at the same moment with the
/// same suggested code: the second gets 409 (B4) and retries.
/// </summary>
internal sealed class CreateBomNodeCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateBomNodeCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(CreateBomNodeCommand command, CancellationToken cancellationToken)
    {
        var (parent, tree) = await BomNodeLoader.LoadWithTreeAsync(db, command.ParentId, forChange: false, cancellationToken);
        if (parent is null)
        {
            return BomNodeErrors.NotFound;
        }

        if (tree.Level(parent.Id) + 1 > BomTree.MaxDepth)
        {
            return BomNodeErrors.TooDeep;
        }

        if (tree.ExceedsQuantityLimit(parent.Id, command.Quantity, nodeId: null))
        {
            return BomNodeErrors.QuantityTooLarge;
        }

        var code = string.IsNullOrWhiteSpace(command.Code)
            ? await BomNodeChecks.SuggestChildCodeAsync(db, parent, cancellationToken)
            : command.Code.Trim();

        var free = await BomNodeChecks.CodeFreeAsync(db, code, exceptId: null, cancellationToken);
        if (free.IsFailure)
        {
            return free.Error;
        }

        var owner = await BomNodeChecks.OwnerExistsAsync(db, command.OwnerId, cancellationToken);
        if (owner.IsFailure)
        {
            return owner.Error;
        }

        var node = BomNode.CreateChild(
            parent, code, command.Name, command.Description, command.Discipline, command.OwnerId, command.Quantity, command.Unit);
        db.BomNodes.Add(node);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return node.ToResponse(new BomTree([.. tree.Nodes, node]), [], await BomNodeOwners.NameAsync(db, node, cancellationToken), NodeVersionInfo.None);
    }
}
