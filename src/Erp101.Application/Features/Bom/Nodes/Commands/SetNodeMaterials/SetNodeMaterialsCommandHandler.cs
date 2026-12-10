using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetNodeMaterials;

internal sealed class SetNodeMaterialsCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<SetNodeMaterialsCommand, BomNodeResponse>
{
    public async ValueTask<Result<BomNodeResponse>> Handle(SetNodeMaterialsCommand command, CancellationToken cancellationToken)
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

        var ids = command.Materials.Select(m => m.MaterialId).ToList();
        if (await db.Materials.CountAsync(m => ids.Contains(m.Id), cancellationToken) != ids.Count)
        {
            return MaterialErrors.NotFound; // P6
        }

        node.SetMaterials(command.Materials.Select(m => (m.MaterialId, m.Quantity)));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return node.ToResponse(tree, await NodeMaterials.LoadAsync(db, node, cancellationToken), await BomNodeOwners.NameAsync(db, node, cancellationToken), await NodeVersionInfos.LoadAsync(db, node, cancellationToken));
    }
}
