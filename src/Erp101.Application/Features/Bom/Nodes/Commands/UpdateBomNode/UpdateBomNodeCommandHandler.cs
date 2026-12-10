using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.UpdateBomNode;

internal sealed class UpdateBomNodeCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateBomNodeCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(UpdateBomNodeCommand command, CancellationToken cancellationToken)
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

        if (node.ParentId is { } parentId && command.Quantity != node.Quantity
            && tree.ExceedsQuantityLimit(parentId, command.Quantity, node.Id))
        {
            return BomNodeErrors.QuantityTooLarge;
        }

        var code = command.Code.Trim();
        var free = await BomNodeChecks.CodeFreeAsync(db, code, node.Id, cancellationToken);
        if (free.IsFailure)
        {
            return free.Error;
        }

        var owner = await BomNodeChecks.OwnerExistsAsync(db, command.OwnerId, cancellationToken);
        if (owner.IsFailure)
        {
            return owner.Error;
        }

        node.Update(code, command.Name, command.Description, command.Discipline, command.OwnerId, command.Quantity, command.Unit);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return node.ToResponse(new BomTree(tree.Nodes), await NodeMaterials.LoadAsync(db, node, cancellationToken), await BomNodeOwners.NameAsync(db, node, cancellationToken), await NodeVersionInfos.LoadAsync(db, node, cancellationToken)); // rebuilt: a new code can change the sibling order
    }
}
